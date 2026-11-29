-- Tile Explorer -- 3ple Match: Server-Authoritative Economy/Sync RPCs & Published Level Catalog Seed
-- All mutation RPCs are SECURITY INVOKER with EXECUTE granted exclusively to service_role (Edge Functions).

create or replace function public.server_submit_level_result(
  p_user_id uuid,
  p_level_number integer,
  p_stars_earned integer,
  p_move_count integer,
  p_idempotency_key text
)
returns jsonb
language plpgsql
security invoker
set search_path = ''
as $$
declare
  v_existing_tx uuid;
  v_level_exists boolean;
  v_prev_stars integer := 0;
  v_base_reward integer := 30;
  v_star_bonus integer := 0;
  v_coins_granted integer := 0;
  v_new_coins bigint;
  v_new_highest integer;
  v_new_total_stars integer;
begin
  if p_level_number < 1 or p_level_number > 30 then
    raise exception 'Invalid level_number: %', p_level_number;
  end if;
  if p_stars_earned < 1 or p_stars_earned > 3 then
    raise exception 'Invalid stars_earned: %', p_stars_earned;
  end if;
  if p_move_count < 1 then
    raise exception 'Invalid move_count: %', p_move_count;
  end if;
  if coalesce(char_length(trim(p_idempotency_key)), 0) = 0 then
    raise exception 'idempotency_key is required';
  end if;

  -- Lock inventory row for atomic balance update & idempotency check
  insert into public.player_inventory (user_id) values (p_user_id) on conflict (user_id) do nothing;
  insert into public.player_progress (user_id) values (p_user_id) on conflict (user_id) do nothing;

  select coins into v_new_coins from public.player_inventory where user_id = p_user_id for update;

  select id into v_existing_tx from public.coin_transactions where idempotency_key = p_idempotency_key;
  if v_existing_tx is not null then
    select highest_unlocked_level, total_stars into v_new_highest, v_new_total_stars
    from public.player_progress where user_id = p_user_id;

    return jsonb_build_object(
      'duplicate', true,
      'coins_granted', 0,
      'coins', v_new_coins,
      'highest_unlocked_level', v_new_highest,
      'total_stars', v_new_total_stars
    );
  end if;

  select exists(select 1 from public.game_levels where level_id = p_level_number and is_published = true)
    into v_level_exists;
  if v_level_exists then
    select coalesce((level_config->>'coin_reward')::integer, 30)
      into v_base_reward
      from public.game_levels
      where level_id = p_level_number;
  end if;

  select stars_earned into v_prev_stars
  from public.player_level_records
  where user_id = p_user_id and level_number = p_level_number;

  if not found then
    v_prev_stars := 0;
  end if;

  if v_prev_stars = 0 then
    v_star_bonus := case when p_stars_earned = 3 then 20 else 0 end;
    v_coins_granted := v_base_reward + v_star_bonus;
  else
    v_coins_granted := greatest(5, v_base_reward / 4);
  end if;

  insert into public.player_level_records (user_id, level_number, stars_earned, best_moves)
  values (p_user_id, p_level_number, p_stars_earned, p_move_count)
  on conflict (user_id, level_number) do update set
    stars_earned = greatest(public.player_level_records.stars_earned, excluded.stars_earned),
    best_moves = least(public.player_level_records.best_moves, excluded.best_moves),
    updated_at = now();

  select coalesce(sum(stars_earned), 0) into v_new_total_stars
  from public.player_level_records
  where user_id = p_user_id;

  update public.player_progress
  set highest_unlocked_level = least(30, greatest(highest_unlocked_level, least(30, p_level_number + 1))),
      current_level = least(30, greatest(current_level, least(30, p_level_number + 1))),
      total_stars = v_new_total_stars,
      save_version = save_version + 1
  where user_id = p_user_id
  returning highest_unlocked_level into v_new_highest;

  update public.player_inventory
  set coins = coins + v_coins_granted
  where user_id = p_user_id
  returning coins into v_new_coins;

  insert into public.coin_transactions (user_id, amount, reason, idempotency_key, metadata)
  values (
    p_user_id,
    v_coins_granted,
    'level_complete',
    p_idempotency_key,
    jsonb_build_object('level_number', p_level_number, 'stars', p_stars_earned, 'moves', p_move_count)
  );

  return jsonb_build_object(
    'duplicate', false,
    'coins_granted', v_coins_granted,
    'coins', v_new_coins,
    'highest_unlocked_level', v_new_highest,
    'total_stars', v_new_total_stars
  );
end;
$$;

create or replace function public.server_spend_coins(
  p_user_id uuid,
  p_amount integer,
  p_reason text,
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
  v_coins bigint;
begin
  if p_amount < 1 or p_amount > 10000 then
    raise exception 'Invalid spend amount: %', p_amount;
  end if;
  if coalesce(char_length(trim(p_idempotency_key)), 0) = 0 then
    raise exception 'idempotency_key is required';
  end if;

  insert into public.player_inventory (user_id) values (p_user_id) on conflict (user_id) do nothing;
  select coins into v_coins from public.player_inventory where user_id = p_user_id for update;

  select id into v_existing_tx from public.coin_transactions where idempotency_key = p_idempotency_key;
  if v_existing_tx is not null then
    return jsonb_build_object('success', true, 'duplicate', true, 'coins', v_coins);
  end if;

  if v_coins < p_amount then
    return jsonb_build_object('success', false, 'duplicate', false, 'error', 'insufficient_coins', 'coins', v_coins);
  end if;

  update public.player_inventory
  set coins = coins - p_amount
  where user_id = p_user_id
  returning coins into v_coins;

  insert into public.coin_transactions (user_id, amount, reason, idempotency_key, metadata)
  values (p_user_id, -p_amount, coalesce(nullif(trim(p_reason), ''), 'spend'), p_idempotency_key, coalesce(p_metadata, '{}'::jsonb));

  return jsonb_build_object('success', true, 'duplicate', false, 'coins', v_coins);
end;
$$;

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
  v_reward integer;
  v_coins bigint;
begin
  if coalesce(char_length(trim(p_idempotency_key)), 0) = 0 then
    raise exception 'idempotency_key is required';
  end if;

  -- Strictly server-controlled reward table (never accepts client coin amounts)
  v_reward := case p_activity
    when 'first_daily_victory' then 25
    when 'daily_challenge' then 100
    when 'milestone_bonus' then 50
    else 0
  end;

  if v_reward <= 0 then
    raise exception 'Unsupported or gated reward activity: %', p_activity;
  end if;

  insert into public.player_inventory (user_id) values (p_user_id) on conflict (user_id) do nothing;
  select coins into v_coins from public.player_inventory where user_id = p_user_id for update;

  select id into v_existing_tx from public.coin_transactions where idempotency_key = p_idempotency_key;
  if v_existing_tx is not null then
    return jsonb_build_object('duplicate', true, 'coins_granted', 0, 'coins', v_coins);
  end if;

  update public.player_inventory
  set coins = coins + v_reward
  where user_id = p_user_id
  returning coins into v_coins;

  insert into public.coin_transactions (user_id, amount, reason, idempotency_key, metadata)
  values (p_user_id, v_reward, p_activity, p_idempotency_key, coalesce(p_metadata, '{}'::jsonb));

  return jsonb_build_object('duplicate', false, 'coins_granted', v_reward, 'coins', v_coins);
end;
$$;

create or replace function public.server_claim_daily_reward(
  p_user_id uuid,
  p_idempotency_key text
)
returns jsonb
language plpgsql
security invoker
set search_path = ''
as $$
declare
  v_today date := (now() at time zone 'utc')::date;
  v_already boolean;
  v_total_claims integer;
  v_reward_day integer;
  v_coins_granted integer := 0;
  v_hint_granted integer := 0;
  v_shuffle_granted integer := 0;
  v_hammer_granted integer := 0;
  v_coins bigint;
begin
  insert into public.player_inventory (user_id) values (p_user_id) on conflict (user_id) do nothing;
  select coins into v_coins from public.player_inventory where user_id = p_user_id for update;

  select exists(select 1 from public.daily_reward_claims where user_id = p_user_id and claim_date = v_today)
    into v_already;

  if v_already then
    return jsonb_build_object('claimed', false, 'already_claimed_today', true, 'coins', v_coins);
  end if;

  select count(*) into v_total_claims from public.daily_reward_claims where user_id = p_user_id;
  v_reward_day := (v_total_claims % 7) + 1;

  case v_reward_day
    when 1 then v_coins_granted := 50;
    when 2 then v_hint_granted := 1;
    when 3 then v_coins_granted := 75;
    when 4 then v_shuffle_granted := 1;
    when 5 then v_coins_granted := 100;
    when 6 then v_hammer_granted := 1;
    when 7 then v_coins_granted := 250;
  end case;

  insert into public.daily_reward_claims (user_id, reward_day, claim_date)
  values (p_user_id, v_reward_day, v_today);

  update public.player_inventory
  set coins = coins + v_coins_granted,
      hints = hints + v_hint_granted,
      shuffles = shuffles + v_shuffle_granted,
      hammers = hammers + v_hammer_granted
  where user_id = p_user_id
  returning coins into v_coins;

  if v_coins_granted > 0 then
    insert into public.coin_transactions (user_id, amount, reason, idempotency_key, metadata)
    values (
      p_user_id,
      v_coins_granted,
      'daily_reward_day_' || v_reward_day,
      coalesce(nullif(trim(p_idempotency_key), ''), 'daily:' || p_user_id::text || ':' || v_today::text),
      jsonb_build_object('reward_day', v_reward_day, 'claim_date', v_today)
    )
    on conflict (idempotency_key) do nothing;
  end if;

  return jsonb_build_object(
    'claimed', true,
    'already_claimed_today', false,
    'reward_day', v_reward_day,
    'coins_granted', v_coins_granted,
    'hints_granted', v_hint_granted,
    'shuffles_granted', v_shuffle_granted,
    'hammers_granted', v_hammer_granted,
    'coins', v_coins
  );
end;
$$;

create or replace function public.server_sync_progress(
  p_user_id uuid,
  p_highest_unlocked_level integer,
  p_records jsonb
)
returns jsonb
language plpgsql
security invoker
set search_path = ''
as $$
declare
  v_rec jsonb;
  v_lvl integer;
  v_stars integer;
  v_moves integer;
  v_total_stars integer;
  v_highest integer;
  v_coins bigint;
  v_merged_records jsonb;
begin
  insert into public.player_progress (user_id) values (p_user_id) on conflict (user_id) do nothing;
  insert into public.player_inventory (user_id) values (p_user_id) on conflict (user_id) do nothing;

  -- Reconcile per-level records monotonically so newer cloud progress is never rolled back
  if jsonb_typeof(p_records) = 'array' then
    for v_rec in select * from jsonb_array_elements(p_records)
    loop
      v_lvl := coalesce((v_rec->>'levelNumber')::integer, 0);
      v_stars := coalesce((v_rec->>'starsEarned')::integer, 0);
      v_moves := greatest(1, coalesce((v_rec->>'bestMoves')::integer, 999));

      if v_lvl between 1 and 30 and v_stars between 1 and 3 then
        insert into public.player_level_records (user_id, level_number, stars_earned, best_moves)
        values (p_user_id, v_lvl, v_stars, v_moves)
        on conflict (user_id, level_number) do update set
          stars_earned = greatest(public.player_level_records.stars_earned, excluded.stars_earned),
          best_moves = least(public.player_level_records.best_moves, excluded.best_moves),
          updated_at = now();
      end if;
    end loop;
  end if;

  select coalesce(sum(stars_earned), 0) into v_total_stars
  from public.player_level_records where user_id = p_user_id;

  update public.player_progress
  set highest_unlocked_level = least(30, greatest(highest_unlocked_level, greatest(1, coalesce(p_highest_unlocked_level, 1)))),
      current_level = least(30, greatest(current_level, greatest(1, coalesce(p_highest_unlocked_level, 1)))),
      total_stars = v_total_stars,
      save_version = save_version + 1
  where user_id = p_user_id
  returning highest_unlocked_level into v_highest;

  select coins into v_coins from public.player_inventory where user_id = p_user_id;

  select coalesce(
    jsonb_agg(
      jsonb_build_object(
        'levelNumber', level_number,
        'starsEarned', stars_earned,
        'bestMoves', best_moves
      )
      order by level_number asc
    ),
    '[]'::jsonb
  ) into v_merged_records
  from public.player_level_records
  where user_id = p_user_id;

  return jsonb_build_object(
    'highestUnlockedLevel', v_highest,
    'totalStars', v_total_stars,
    'coins', v_coins,
    'records', v_merged_records
  );
end;
$$;

-- Restrict server RPC execution strictly to service_role (never callable directly by anon/authenticated)
revoke all on function public.server_submit_level_result(uuid, integer, integer, integer, text) from public, anon, authenticated;
grant execute on function public.server_submit_level_result(uuid, integer, integer, integer, text) to service_role;

revoke all on function public.server_spend_coins(uuid, integer, text, text, jsonb) from public, anon, authenticated;
grant execute on function public.server_spend_coins(uuid, integer, text, text, jsonb) to service_role;

revoke all on function public.server_grant_game_reward(uuid, text, text, jsonb) from public, anon, authenticated;
grant execute on function public.server_grant_game_reward(uuid, text, text, jsonb) to service_role;

revoke all on function public.server_claim_daily_reward(uuid, text) from public, anon, authenticated;
grant execute on function public.server_claim_daily_reward(uuid, text) to service_role;

revoke all on function public.server_sync_progress(uuid, integer, jsonb) from public, anon, authenticated;
grant execute on function public.server_sync_progress(uuid, integer, jsonb) to service_role;

-- Seed 30 curated published game levels metadata matching CuratedLevelPackBuilder
insert into public.game_levels (level_id, world_id, config_version, level_config, is_published)
values
  (1, 1, 1, '{"title":"First Steps","stage":"Beginner","tiles":12,"coin_reward":27}', true),
  (2, 1, 1, '{"title":"Twin Columns","stage":"Beginner","tiles":12,"coin_reward":29}', true),
  (3, 1, 1, '{"title":"Sunlit Steps","stage":"Beginner","tiles":15,"coin_reward":31}', true),
  (4, 1, 1, '{"title":"Double Deck","stage":"Beginner","tiles":15,"coin_reward":33}', true),
  (5, 1, 1, '{"title":"Meadow Cross","stage":"Beginner","tiles":18,"coin_reward":35}', true),
  (6, 1, 1, '{"title":"Garden Ring","stage":"Beginner","tiles":18,"coin_reward":37}', true),
  (7, 1, 1, '{"title":"Twin Hills","stage":"Beginner","tiles":21,"coin_reward":39}', true),
  (8, 1, 1, '{"title":"Lantern Court","stage":"Beginner","tiles":21,"coin_reward":41}', true),
  (9, 1, 1, '{"title":"Terrace Steps","stage":"Beginner","tiles":24,"coin_reward":43}', true),
  (10, 1, 1, '{"title":"Meadow Gate","stage":"Beginner","tiles":24,"coin_reward":45}', true),
  (11, 2, 1, '{"title":"Amber Arch","stage":"Explorer","tiles":24,"coin_reward":48}', true),
  (12, 2, 1, '{"title":"Amber Pyramid","stage":"Explorer","tiles":27,"coin_reward":51}', true),
  (13, 2, 1, '{"title":"Bridge Crossing","stage":"Explorer","tiles":27,"coin_reward":54}', true),
  (14, 2, 1, '{"title":"Diamond Plaza","stage":"Explorer","tiles":30,"coin_reward":57}', true),
  (15, 2, 1, '{"title":"Twin Pagodas","stage":"Explorer","tiles":30,"coin_reward":60}', true),
  (16, 2, 1, '{"title":"Fountain Court","stage":"Explorer","tiles":30,"coin_reward":63}', true),
  (17, 2, 1, '{"title":"Stepped Ziggurat","stage":"Explorer","tiles":33,"coin_reward":66}', true),
  (18, 2, 1, '{"title":"Chevron Wing","stage":"Explorer","tiles":33,"coin_reward":69}', true),
  (19, 2, 1, '{"title":"Fortress Walls","stage":"Explorer","tiles":36,"coin_reward":72}', true),
  (20, 2, 1, '{"title":"Explorer Crown","stage":"Explorer","tiles":36,"coin_reward":75}', true),
  (21, 3, 1, '{"title":"Vault Entrance","stage":"Adventurer","tiles":36,"coin_reward":80}', true),
  (22, 3, 1, '{"title":"Obsidian Cross","stage":"Adventurer","tiles":36,"coin_reward":85}', true),
  (23, 3, 1, '{"title":"Sanctum Pillars","stage":"Adventurer","tiles":39,"coin_reward":90}', true),
  (24, 3, 1, '{"title":"Double Diamond","stage":"Adventurer","tiles":39,"coin_reward":95}', true),
  (25, 3, 1, '{"title":"Spiral Rise","stage":"Adventurer","tiles":39,"coin_reward":100}', true),
  (26, 3, 1, '{"title":"Royal Citadel","stage":"Adventurer","tiles":42,"coin_reward":105}', true),
  (27, 3, 1, '{"title":"Cathedral Nave","stage":"Adventurer","tiles":42,"coin_reward":110}', true),
  (28, 3, 1, '{"title":"Mirror Labyrinth","stage":"Adventurer","tiles":42,"coin_reward":115}', true),
  (29, 3, 1, '{"title":"Starburst Spire","stage":"Adventurer","tiles":45,"coin_reward":120}', true),
  (30, 3, 1, '{"title":"Grand Finale","stage":"Adventurer","tiles":45,"coin_reward":125}', true)
on conflict (level_id) do update set
  world_id = excluded.world_id,
  config_version = excluded.config_version,
  level_config = excluded.level_config,
  is_published = excluded.is_published;
