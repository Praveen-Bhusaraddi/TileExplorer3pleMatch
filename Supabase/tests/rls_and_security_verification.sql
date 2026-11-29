-- Automated RLS Isolation, Client-Write Denial, Idempotency & Monotonic Sync Verification
-- Runs inside a transaction and rolls back so zero test fixtures remain in the database.

begin;

-- 1. Create two isolated test users in auth.users
insert into auth.users (id, instance_id, aud, role, email, encrypted_password, email_confirmed_at, raw_app_meta_data, raw_user_meta_data, created_at, updated_at)
values
  ('11111111-1111-4111-8111-111111111111', '00000000-0000-0000-0000-000000000000', 'authenticated', 'authenticated', 'rls_user_a@example.test', '$2a$10$testhash', now(), '{"provider":"email","providers":["email"]}', '{}', now(), now()),
  ('22222222-2222-4222-8222-222222222222', '00000000-0000-0000-0000-000000000000', 'authenticated', 'authenticated', 'rls_user_b@example.test', '$2a$10$testhash', now(), '{"provider":"email","providers":["email"]}', '{}', now(), now())
on conflict (id) do nothing;

do $$
declare
  v_coins_a bigint;
  v_coins_b bigint;
  v_res1 jsonb;
  v_res2 jsonb;
  v_spend_fail jsonb;
  v_daily1 jsonb;
  v_daily2 jsonb;
  v_sync1 jsonb;
  v_sync2 jsonb;
  v_ad1 jsonb;
  v_ad2 jsonb;
  v_iap1 jsonb;
  v_iap2 jsonb;
  v_sub1 jsonb;
  v_refund jsonb;
  v_state jsonb;
  v_visible_count integer;
begin
  -- Verify on_auth_user_created trigger initialized starter rows
  select coins into v_coins_a from public.player_inventory where user_id = '11111111-1111-4111-8111-111111111111';
  select coins into v_coins_b from public.player_inventory where user_id = '22222222-2222-4222-8222-222222222222';
  if v_coins_a <> 100 or v_coins_b <> 100 then
    raise exception 'Starter inventory coins mismatch: a=%, b=%', v_coins_a, v_coins_b;
  end if;

  -- Verify idempotent level completion reward (1st grant vs duplicate key)
  v_res1 := public.server_submit_level_result('11111111-1111-4111-8111-111111111111', 1, 3, 12, 'test-lvl1-key-001');
  v_res2 := public.server_submit_level_result('11111111-1111-4111-8111-111111111111', 1, 3, 12, 'test-lvl1-key-001');
  if (v_res1->>'duplicate')::boolean <> false or (v_res1->>'coins_granted')::integer <> 47 then
    raise exception 'Unexpected 1st level result: %', v_res1;
  end if;
  if (v_res2->>'duplicate')::boolean <> true or (v_res2->>'coins_granted')::integer <> 0 then
    raise exception 'Duplicate idempotency failed: %', v_res2;
  end if;

  -- Verify over-balance spend is rejected without negative balance
  v_spend_fail := public.server_spend_coins('11111111-1111-4111-8111-111111111111', 9999, 'hint', 'test-spend-fail-001', '{}'::jsonb);
  if (v_spend_fail->>'success')::boolean <> false or (v_spend_fail->>'error') <> 'insufficient_coins' then
    raise exception 'Over-balance spend was not rejected: %', v_spend_fail;
  end if;

  -- Verify server UTC daily reward cannot be claimed twice same day
  v_daily1 := public.server_claim_daily_reward('11111111-1111-4111-8111-111111111111', 'test-daily-001');
  v_daily2 := public.server_claim_daily_reward('11111111-1111-4111-8111-111111111111', 'test-daily-002');
  if (v_daily1->>'claimed')::boolean <> true or (v_daily2->>'already_claimed_today')::boolean <> true then
    raise exception 'Daily claim guard failed: first=%, second=%', v_daily1, v_daily2;
  end if;

  -- Verify monotonic offline sync never rolls back newer cloud progress
  v_sync1 := public.server_sync_progress('11111111-1111-4111-8111-111111111111', 6, '[{"levelNumber":5,"starsEarned":3,"bestMoves":18}]'::jsonb);
  v_sync2 := public.server_sync_progress('11111111-1111-4111-8111-111111111111', 2, '[{"levelNumber":5,"starsEarned":1,"bestMoves":30}]'::jsonb);
  if (v_sync1->>'highestUnlockedLevel')::integer <> 6 or (v_sync2->>'highestUnlockedLevel')::integer <> 6 then
    raise exception 'Monotonic sync rolled back progress: s1=%, s2=%', v_sync1, v_sync2;
  end if;

  -- Verify rewarded ad reward is idempotent
  v_ad1 := public.server_grant_game_reward('11111111-1111-4111-8111-111111111111', 'rewarded_ad_coins', 'test-rewarded-001', '{}'::jsonb);
  v_ad2 := public.server_grant_game_reward('11111111-1111-4111-8111-111111111111', 'rewarded_ad_coins', 'test-rewarded-001', '{}'::jsonb);
  if (v_ad1->>'coins_granted')::integer <> 50 or (v_ad2->>'duplicate')::boolean <> true then
    raise exception 'Rewarded ad idempotency failed: ad1=%, ad2=%', v_ad1, v_ad2;
  end if;

  -- Verify duplicate purchase transaction_id does NOT grant coins twice
  v_iap1 := public.server_verify_store_purchase('11111111-1111-4111-8111-111111111111', 'google_play', 'coins_500', 'tx-dup-001', 'test_sql');
  v_iap2 := public.server_verify_store_purchase('11111111-1111-4111-8111-111111111111', 'google_play', 'coins_500', 'tx-dup-001', 'test_sql');
  if (v_iap1->>'duplicate')::boolean <> false or (v_iap2->>'duplicate')::boolean <> true or (v_iap1->>'coins')::bigint <> (v_iap2->>'coins')::bigint then
    raise exception 'Duplicate IAP notification granted twice: p1=%, p2=%', v_iap1, v_iap2;
  end if;

  -- Verify subscription grant & refund/expiry revocation drops premium access
  v_sub1 := public.server_verify_store_purchase('11111111-1111-4111-8111-111111111111', 'apple_app_store', 'tile_explorer_premium_monthly', 'tx-sub-001', 'test_sql');
  if (v_sub1->>'premiumPlus')::boolean <> true or (v_sub1->>'removeAds')::boolean <> true then
    raise exception 'Subscription activation failed: %', v_sub1;
  end if;
  v_refund := public.server_update_purchase_status('tx-sub-001', 'refunded', 'revoked', null);
  v_state := public.server_get_monetization_state('11111111-1111-4111-8111-111111111111');
  if (v_refund->>'verificationStatus') <> 'refunded' or (v_state->>'premiumPlus')::boolean <> false or (v_state->>'removeAds')::boolean <> false then
    raise exception 'Refunded subscription kept premium access! state=%', v_state;
  end if;

  -- Simulate authenticated client User A for RLS & privilege checks
  perform set_config('request.jwt.claim.sub', '11111111-1111-4111-8111-111111111111', true);
  perform set_config('request.jwt.claim.role', 'authenticated', true);
  execute 'set local role authenticated';

  -- User A must only see own row in player_inventory (User B is invisible)
  select count(*) into v_visible_count from public.player_inventory;
  if v_visible_count <> 1 then
    raise exception 'RLS leak in player_inventory: visible_count=%', v_visible_count;
  end if;

  select count(*) into v_visible_count from public.player_inventory where user_id = '22222222-2222-4222-8222-222222222222';
  if v_visible_count <> 0 then
    raise exception 'RLS leak: User A read User B inventory!';
  end if;

  -- Direct client coin tampering must fail with insufficient_privilege
  begin
    update public.player_inventory set coins = 999999 where user_id = '11111111-1111-4111-8111-111111111111';
    raise exception 'SECURITY FAILURE: authenticated client directly updated player_inventory!';
  exception when insufficient_privilege then
    null;
  end;

  -- Direct client RPC execution of server reward / purchase functions must fail
  begin
    perform public.server_grant_game_reward('11111111-1111-4111-8111-111111111111', 'daily_challenge', 'cheat-001', '{}'::jsonb);
    raise exception 'SECURITY FAILURE: authenticated client directly invoked server_grant_game_reward!';
  exception when insufficient_privilege then
    null;
  end;

  begin
    perform public.server_verify_store_purchase('11111111-1111-4111-8111-111111111111', 'google_play', 'coins_10000', 'cheat-iap-001', 'cheat');
    raise exception 'SECURITY FAILURE: authenticated client directly invoked server_verify_store_purchase!';
  exception when insufficient_privilege then
    null;
  end;

  -- Direct client insert into purchases / entitlements must fail
  begin
    insert into public.entitlements (user_id, entitlement_id, status, source)
    values ('11111111-1111-4111-8111-111111111111', 'remove_ads', 'active', 'cheat');
    raise exception 'SECURITY FAILURE: authenticated client directly wrote entitlements!';
  exception when insufficient_privilege then
    null;
  end;

  execute 'reset role';
end $$;

select 'ALL_RLS_AND_MONETIZATION_CHECKS_PASSED' as verification_status;

rollback;
