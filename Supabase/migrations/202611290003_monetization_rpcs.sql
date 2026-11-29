-- Milestone 5: Monetization RPCs (Verified Store Purchases, Entitlement Lifecycle & Rewarded Ad Grants)
-- Apply via Supabase CLI or MCP `apply_migration`.

create or replace function public.server_grant_game_reward(
  p_user_id uuid,
  p_activity text,
  p_idempotency_key text,
  p_metadata jsonb default '{}'::jsonb
)
returns jsonb
language plpgsql
security invoker
set search_path = ''
as $$
declare
  v_existing_tx uuid;
  v_coin_reward integer := 0;
  v_hint_reward integer := 0;
  v_coins bigint;
  v_hints integer;
  v_today_date date := (now() at time zone 'utc')::date;
  v_daily_ad_count integer := 0;
begin
  if coalesce(char_length(trim(p_idempotency_key)), 0) = 0 then
    raise exception 'idempotency_key is required';
  end if;

  insert into public.player_inventory (user_id) values (p_user_id) on conflict (user_id) do nothing;
  select coins, hints into v_coins, v_hints from public.player_inventory where user_id = p_user_id for update;

  -- Idempotency check runs before rate-limit checks so retries stay deterministic
  select id into v_existing_tx from public.coin_transactions where idempotency_key = p_idempotency_key;
  if v_existing_tx is not null then
    return jsonb_build_object(
      'duplicate', true,
      'coins_granted', 0,
      'hints_granted', 0,
      'coins', v_coins,
      'hints', v_hints
    );
  end if;

  case p_activity
    when 'first_daily_victory' then v_coin_reward := 25;
    when 'daily_challenge' then v_coin_reward := 100;
    when 'milestone_bonus' then v_coin_reward := 50;
    when 'rewarded_ad_coins' then v_coin_reward := 50;
    when 'rewarded_ad_hint' then v_hint_reward := 1;
    else
      raise exception 'Unsupported or gated reward activity: %', p_activity;
  end case;

  if p_activity = 'rewarded_ad_coins' then
    select count(*) into v_daily_ad_count
    from public.coin_transactions
    where user_id = p_user_id
      and reason = 'rewarded_ad_coins'
      and (created_at at time zone 'utc')::date = v_today_date;

    if v_daily_ad_count >= 10 then
      return jsonb_build_object(
        'duplicate', false,
        'rate_limited', true,
        'error', 'daily_rewarded_ad_limit_reached',
        'coins_granted', 0,
        'hints_granted', 0,
        'coins', v_coins,
        'hints', v_hints
      );
    end if;
  elsif p_activity = 'rewarded_ad_hint' then
    select count(*) into v_daily_ad_count
    from public.coin_transactions
    where user_id = p_user_id
      and reason = 'rewarded_ad_hint'
      and (created_at at time zone 'utc')::date = v_today_date;

    if v_daily_ad_count >= 5 then
      return jsonb_build_object(
        'duplicate', false,
        'rate_limited', true,
        'error', 'daily_rewarded_hint_limit_reached',
        'coins_granted', 0,
        'hints_granted', 0,
        'coins', v_coins,
        'hints', v_hints
      );
    end if;
  end if;

  update public.player_inventory
  set coins = coins + v_coin_reward,
      hints = hints + v_hint_reward
  where user_id = p_user_id
  returning coins, hints into v_coins, v_hints;

  insert into public.coin_transactions (user_id, amount, reason, idempotency_key, metadata)
  values (p_user_id, v_coin_reward, p_activity, p_idempotency_key, coalesce(p_metadata, '{}'::jsonb));

  return jsonb_build_object(
    'duplicate', false,
    'rate_limited', false,
    'coins_granted', v_coin_reward,
    'hints_granted', v_hint_reward,
    'coins', v_coins,
    'hints', v_hints
  );
end;
$$;

create or replace function public.server_get_monetization_state(
  p_user_id uuid
)
returns jsonb
language plpgsql
security invoker
set search_path = ''
as $$
declare
  v_today date := (now() at time zone 'utc')::date;
  v_coins bigint := 100;
  v_hints integer := 3;
  v_undos integer := 3;
  v_shuffles integer := 2;
  v_hammers integer := 1;
  v_remove_ads boolean := false;
  v_premium_plus boolean := false;
  v_premium_until timestamptz := null;
  v_daily_claimed boolean := false;
  v_total_claims integer := 0;
  v_next_day integer := 1;
begin
  insert into public.player_inventory (user_id) values (p_user_id) on conflict (user_id) do nothing;

  -- Expire timed entitlements whose valid_until has passed
  update public.entitlements
  set status = 'expired',
      updated_at = now()
  where user_id = p_user_id
    and status in ('active', 'grace_period')
    and valid_until is not null
    and valid_until <= now();

  select coins, hints, undos, shuffles, hammers
    into v_coins, v_hints, v_undos, v_shuffles, v_hammers
    from public.player_inventory
    where user_id = p_user_id;

  select exists(
    select 1 from public.entitlements
    where user_id = p_user_id
      and entitlement_id = 'remove_ads'
      and status = 'active'
  ) into v_remove_ads;

  select valid_until
    into v_premium_until
    from public.entitlements
    where user_id = p_user_id
      and entitlement_id = 'premium_plus'
      and status in ('active', 'grace_period')
      and (valid_until is null or valid_until > now())
    limit 1;

  v_premium_plus := found;

  select exists(
    select 1 from public.daily_reward_claims
    where user_id = p_user_id and claim_date = v_today
  ) into v_daily_claimed;

  select count(*) into v_total_claims
  from public.daily_reward_claims
  where user_id = p_user_id;

  v_next_day := (v_total_claims % 7) + 1;

  return jsonb_build_object(
    'coins', v_coins,
    'hints', v_hints,
    'undos', v_undos,
    'shuffles', v_shuffles,
    'hammers', v_hammers,
    'removeAds', (v_remove_ads or v_premium_plus),
    'removeAdsLifetime', v_remove_ads,
    'premiumPlus', v_premium_plus,
    'premiumValidUntil', v_premium_until,
    'dailyClaimedToday', v_daily_claimed,
    'nextRewardDay', v_next_day
  );
end;
$$;

create or replace function public.server_verify_store_purchase(
  p_user_id uuid,
  p_store text,
  p_product_id text,
  p_store_transaction_id text,
  p_verification_mode text default 'store_api',
  p_valid_until timestamptz default null,
  p_metadata jsonb default '{}'::jsonb
)
returns jsonb
language plpgsql
security invoker
set search_path = ''
as $$
declare
  v_existing_user uuid;
  v_existing_status text;
  v_coins_grant integer := 0;
  v_hints_grant integer := 0;
  v_undos_grant integer := 0;
  v_shuffles_grant integer := 0;
  v_hammers_grant integer := 0;
  v_entitlement_id text := null;
  v_valid_until timestamptz := p_valid_until;
  v_state jsonb;
begin
  if p_store not in ('google_play', 'apple_app_store') then
    raise exception 'Unsupported store: %', p_store;
  end if;

  if coalesce(char_length(trim(p_store_transaction_id)), 0) < 4 then
    raise exception 'Valid store_transaction_id is required.';
  end if;

  insert into public.player_inventory (user_id) values (p_user_id) on conflict (user_id) do nothing;
  perform 1 from public.player_inventory where user_id = p_user_id for update;

  select user_id, verification_status
    into v_existing_user, v_existing_status
    from public.purchases
    where store_transaction_id = p_store_transaction_id;

  if found then
    if v_existing_user <> p_user_id then
      raise exception 'Store transaction is already bound to a different player account.';
    end if;

    v_state := public.server_get_monetization_state(p_user_id);
    if v_existing_status = 'verified' then
      return v_state || jsonb_build_object(
        'verified', true,
        'duplicate', true,
        'status', v_existing_status,
        'productId', p_product_id
      );
    end if;

    return v_state || jsonb_build_object(
      'verified', false,
      'duplicate', true,
      'status', v_existing_status,
      'productId', p_product_id
    );
  end if;

  case p_product_id
    when 'coins_500' then
      v_coins_grant := 500;
    when 'coins_1500' then
      v_coins_grant := 1500;
    when 'coins_4000' then
      v_coins_grant := 4000;
    when 'coins_10000' then
      v_coins_grant := 10000;
    when 'booster_pack' then
      v_coins_grant := 250;
      v_hints_grant := 5;
      v_undos_grant := 5;
      v_shuffles_grant := 3;
      v_hammers_grant := 2;
    when 'ad_free_lifetime' then
      v_entitlement_id := 'remove_ads';
      v_valid_until := null;
    when 'tile_explorer_premium_monthly' then
      v_entitlement_id := 'premium_plus';
      v_valid_until := coalesce(p_valid_until, now() + interval '30 days');
      v_coins_grant := 200;
    when 'tile_explorer_premium_yearly' then
      v_entitlement_id := 'premium_plus';
      v_valid_until := coalesce(p_valid_until, now() + interval '365 days');
      v_coins_grant := 500;
    else
      raise exception 'Unknown product_id: %', p_product_id;
  end case;

  insert into public.purchases (
    user_id,
    store,
    product_id,
    store_transaction_id,
    verification_status,
    purchased_at
  )
  values (
    p_user_id,
    p_store,
    p_product_id,
    p_store_transaction_id,
    'verified',
    now()
  );

  if v_coins_grant > 0 or v_hints_grant > 0 or v_undos_grant > 0 or v_shuffles_grant > 0 or v_hammers_grant > 0 then
    update public.player_inventory
    set coins = coins + v_coins_grant,
        hints = hints + v_hints_grant,
        undos = undos + v_undos_grant,
        shuffles = shuffles + v_shuffles_grant,
        hammers = hammers + v_hammers_grant
    where user_id = p_user_id;

    insert into public.coin_transactions (user_id, amount, reason, idempotency_key, metadata)
    values (
      p_user_id,
      v_coins_grant,
      'iap_' || p_product_id,
      'iap:' || p_store || ':' || p_store_transaction_id,
      jsonb_build_object('product_id', p_product_id, 'store', p_store, 'mode', p_verification_mode) || coalesce(p_metadata, '{}'::jsonb)
    )
    on conflict (idempotency_key) do nothing;
  end if;

  if v_entitlement_id is not null then
    insert into public.entitlements (user_id, entitlement_id, status, valid_until, source)
    values (p_user_id, v_entitlement_id, 'active', v_valid_until, p_store)
    on conflict (user_id, entitlement_id) do update set
      status = 'active',
      valid_until = coalesce(excluded.valid_until, public.entitlements.valid_until),
      source = excluded.source,
      updated_at = now();
  end if;

  v_state := public.server_get_monetization_state(p_user_id);
  return v_state || jsonb_build_object(
    'verified', true,
    'duplicate', false,
    'status', 'verified',
    'productId', p_product_id
  );
end;
$$;

create or replace function public.server_update_purchase_status(
  p_store_transaction_id text,
  p_new_status text,
  p_entitlement_status text default null,
  p_valid_until timestamptz default null
)
returns jsonb
language plpgsql
security invoker
set search_path = ''
as $$
declare
  v_user_id uuid;
  v_product_id text;
  v_entitlement_id text;
  v_resolved_ent_status text;
begin
  if p_new_status not in ('pending', 'verified', 'rejected', 'refunded') then
    raise exception 'Invalid verification status: %', p_new_status;
  end if;

  select user_id, product_id
    into v_user_id, v_product_id
    from public.purchases
    where store_transaction_id = p_store_transaction_id
    for update;

  if not found then
    raise exception 'Purchase transaction not found: %', p_store_transaction_id;
  end if;

  update public.purchases
  set verification_status = p_new_status
  where store_transaction_id = p_store_transaction_id;

  v_entitlement_id := case v_product_id
    when 'ad_free_lifetime' then 'remove_ads'
    when 'tile_explorer_premium_monthly' then 'premium_plus'
    when 'tile_explorer_premium_yearly' then 'premium_plus'
    else null
  end;

  if v_entitlement_id is not null then
    v_resolved_ent_status := coalesce(
      p_entitlement_status,
      case when p_new_status in ('refunded', 'rejected') then 'revoked' else 'active' end
    );

    if v_resolved_ent_status not in ('active', 'expired', 'revoked', 'grace_period') then
      raise exception 'Invalid entitlement status: %', v_resolved_ent_status;
    end if;

    update public.entitlements
    set status = v_resolved_ent_status,
        valid_until = coalesce(p_valid_until, valid_until),
        updated_at = now()
    where user_id = v_user_id
      and entitlement_id = v_entitlement_id;
  end if;

  return public.server_get_monetization_state(v_user_id) || jsonb_build_object(
    'transactionId', p_store_transaction_id,
    'verificationStatus', p_new_status
  );
end;
$$;

revoke execute on function public.server_grant_game_reward(uuid, text, text, jsonb) from public, anon, authenticated;
revoke execute on function public.server_get_monetization_state(uuid) from public, anon, authenticated;
revoke execute on function public.server_verify_store_purchase(uuid, text, text, text, text, timestamptz, jsonb) from public, anon, authenticated;
revoke execute on function public.server_update_purchase_status(text, text, text, timestamptz) from public, anon, authenticated;

grant execute on function public.server_grant_game_reward(uuid, text, text, jsonb) to service_role;
grant execute on function public.server_get_monetization_state(uuid) to service_role;
grant execute on function public.server_verify_store_purchase(uuid, text, text, text, text, timestamptz, jsonb) to service_role;
grant execute on function public.server_update_purchase_status(text, text, text, timestamptz) to service_role;
