# Tile Explorer -- Supabase Backend Setup

Project Reference: `nhyxxhqylcixbiewwxte` (`ap-south-1`)  
API URL: `https://nhyxxhqylcixbiewwxte.supabase.co`

## Included Files
- `migrations/202611290001_initial_schema.sql` — 11 tables with strict Row Level Security (`(select auth.uid()) = user_id`), least-privilege role grants (`anon`/`authenticated` cannot mutate coins/inventory/records directly), and `on_auth_user_created` profile/progress/inventory provisioning trigger.
- `migrations/202611290002_server_rpcs_and_levels.sql` — 5 atomic idempotent PostgreSQL server RPCs (`EXECUTE` granted exclusively to `service_role`) + 30 published `game_levels` rows.
- `migrations/202611290003_monetization_rpcs.sql` — Rewarded-ad daily caps (`rewarded_ad_coins`, `rewarded_ad_hint`), `server_verify_store_purchase`, `server_update_purchase_status`, and `server_get_monetization_state` entitlement lifecycle RPCs.
- `functions/` — Deno Edge Functions verifying user JWTs and calling server RPCs:
  - `submit-level-result`
  - `spend-coins`
  - `grant-game-reward`
  - `claim-daily-reward`
  - `sync-progress`
  - `verify-purchase`
  - `entitlements`
  - `delete-account`
- `tests/rls_and_security_verification.sql` — Rolled-back transaction verification for RLS isolation, idempotency, over-balance spend prevention, daily reward claim uniqueness, and monotonic offline sync.

## Completing Dashboard Auth & Edge Function Deployment
1. In the **Supabase Dashboard** for project `TileExplorer` (`nhyxxhqylcixbiewwxte`):
   - **Authentication -> Sign In / Providers -> User Signups**: Enable **Allow anonymous sign-ins** and **Allow manual linking** if you want seamless guest-to-email account upgrades.
   - *(Optional for local testing without email verification)*: Toggle email confirmation off for development or confirm sign-up emails normally in production.
2. Deploy the 5 Edge Functions using the Supabase CLI from `d:\TileExplorer`:
   ```powershell
   supabase login
   supabase link --project-ref nhyxxhqylcixbiewwxte --workdir d:\TileExplorer
   supabase functions deploy submit-level-result --workdir d:\TileExplorer
   supabase functions deploy spend-coins --workdir d:\TileExplorer
   supabase functions deploy grant-game-reward --workdir d:\TileExplorer
   supabase functions deploy claim-daily-reward --workdir d:\TileExplorer
   supabase functions deploy sync-progress --workdir d:\TileExplorer
   supabase functions deploy verify-purchase --workdir d:\TileExplorer
   supabase functions deploy entitlements --workdir d:\TileExplorer
   ```
3. **Production Store Verification Secrets (Milestone 5):**
   - Before going live with Google Play Billing / Apple App Store, set verification secrets on Supabase (`supabase secrets set GOOGLE_PLAY_SERVICE_ACCOUNT_JSON=... APPLE_SERVER_API_KEY=...`). Do NOT enable `ALLOW_SANDBOX_TEST_RECEIPTS=true` in production.
4. **Security Reminder:** Never bundle `service_role` or `sb_secret_...` keys in Unity. Only the public project URL and `sb_publishable_...` key live in `UnityProject/Assets/Data/Config/SupabaseConfig.asset`.
