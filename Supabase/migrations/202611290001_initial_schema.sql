-- Tile Explorer -- 3ple Match: Initial Schema & Strict Row Level Security
create schema if not exists private;
revoke all on schema private from public, anon, authenticated;

create or replace function private.set_updated_at()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
  new.updated_at = now();
  return new;
end;
$$;

revoke execute on function private.set_updated_at() from public, anon, authenticated;

create table if not exists public.profiles (
  user_id uuid primary key references auth.users(id) on delete cascade,
  display_name text not null default 'Explorer' check (char_length(display_name) between 1 and 40),
  avatar_id integer not null default 0 check (avatar_id >= 0),
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now()
);

create or replace trigger trg_profiles_updated_at
  before update on public.profiles
  for each row execute function private.set_updated_at();

create table if not exists public.player_progress (
  user_id uuid primary key references auth.users(id) on delete cascade,
  current_level integer not null default 1 check (current_level >= 1),
  total_stars integer not null default 0 check (total_stars >= 0),
  highest_unlocked_level integer not null default 1 check (highest_unlocked_level >= 1),
  save_version integer not null default 1 check (save_version >= 1),
  updated_at timestamptz not null default now()
);

create or replace trigger trg_player_progress_updated_at
  before update on public.player_progress
  for each row execute function private.set_updated_at();

create table if not exists public.player_level_records (
  user_id uuid not null references auth.users(id) on delete cascade,
  level_number integer not null check (level_number >= 1),
  stars_earned integer not null check (stars_earned between 1 and 3),
  best_moves integer not null check (best_moves >= 1),
  updated_at timestamptz not null default now(),
  primary key (user_id, level_number)
);

create or replace trigger trg_player_level_records_updated_at
  before update on public.player_level_records
  for each row execute function private.set_updated_at();

create table if not exists public.player_inventory (
  user_id uuid primary key references auth.users(id) on delete cascade,
  coins bigint not null default 100 check (coins >= 0),
  hints integer not null default 3 check (hints >= 0),
  undos integer not null default 3 check (undos >= 0),
  shuffles integer not null default 2 check (shuffles >= 0),
  hammers integer not null default 1 check (hammers >= 0),
  updated_at timestamptz not null default now()
);

create or replace trigger trg_player_inventory_updated_at
  before update on public.player_inventory
  for each row execute function private.set_updated_at();

create table if not exists public.coin_transactions (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references auth.users(id) on delete cascade,
  amount integer not null check (amount <> 0),
  reason text not null check (char_length(reason) between 1 and 80),
  idempotency_key text not null unique,
  metadata jsonb not null default '{}'::jsonb,
  created_at timestamptz not null default now()
);

create index if not exists coin_transactions_user_created_idx
  on public.coin_transactions (user_id, created_at desc);

create table if not exists public.game_levels (
  level_id integer primary key check (level_id >= 1),
  world_id integer not null check (world_id >= 1),
  config_version integer not null default 1 check (config_version >= 1),
  level_config jsonb not null default '{}'::jsonb,
  is_published boolean not null default false,
  created_at timestamptz not null default now()
);

create index if not exists game_levels_published_world_idx
  on public.game_levels (is_published, world_id, level_id);

create table if not exists public.daily_reward_claims (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references auth.users(id) on delete cascade,
  reward_day integer not null check (reward_day between 1 and 7),
  claim_date date not null,
  claimed_at timestamptz not null default now(),
  unique (user_id, claim_date)
);

create table if not exists public.purchases (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references auth.users(id) on delete cascade,
  store text not null check (store in ('google_play', 'apple_app_store')),
  product_id text not null check (char_length(product_id) between 1 and 120),
  store_transaction_id text not null unique,
  verification_status text not null check (verification_status in ('pending', 'verified', 'rejected', 'refunded')),
  purchased_at timestamptz not null,
  created_at timestamptz not null default now()
);

create index if not exists purchases_user_created_idx
  on public.purchases (user_id, created_at desc);

create table if not exists public.entitlements (
  user_id uuid not null references auth.users(id) on delete cascade,
  entitlement_id text not null check (char_length(entitlement_id) between 1 and 80),
  status text not null check (status in ('active', 'expired', 'revoked', 'grace_period')),
  valid_until timestamptz,
  source text not null check (char_length(source) between 1 and 60),
  updated_at timestamptz not null default now(),
  primary key (user_id, entitlement_id)
);

create or replace trigger trg_entitlements_updated_at
  before update on public.entitlements
  for each row execute function private.set_updated_at();

create table if not exists public.leaderboard_scores (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references auth.users(id) on delete cascade,
  display_name text not null default 'Explorer' check (char_length(display_name) between 1 and 40),
  season_id text not null check (char_length(season_id) between 1 and 40),
  score bigint not null default 0 check (score >= 0),
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now(),
  unique (user_id, season_id)
);

create or replace trigger trg_leaderboard_scores_updated_at
  before update on public.leaderboard_scores
  for each row execute function private.set_updated_at();

create index if not exists leaderboard_scores_season_score_idx
  on public.leaderboard_scores (season_id, score desc);

create table if not exists public.analytics_events (
  id uuid primary key default gen_random_uuid(),
  user_id uuid references auth.users(id) on delete set null,
  session_id text not null check (char_length(session_id) between 1 and 80),
  event_name text not null check (char_length(event_name) between 1 and 80),
  properties jsonb not null default '{}'::jsonb,
  client_timestamp timestamptz not null default now(),
  created_at timestamptz not null default now()
);

create index if not exists analytics_events_user_created_idx
  on public.analytics_events (user_id, created_at desc);

create or replace function private.handle_new_user()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  insert into public.profiles (user_id, display_name)
  values (new.id, 'Explorer')
  on conflict (user_id) do nothing;

  insert into public.player_progress (user_id, current_level, total_stars, highest_unlocked_level, save_version)
  values (new.id, 1, 0, 1, 1)
  on conflict (user_id) do nothing;

  insert into public.player_inventory (user_id, coins, hints, undos, shuffles, hammers)
  values (new.id, 100, 3, 3, 2, 1)
  on conflict (user_id) do nothing;

  return new;
end;
$$;

revoke execute on function private.handle_new_user() from public, anon, authenticated;

create or replace trigger on_auth_user_created
  after insert on auth.users
  for each row execute function private.handle_new_user();

alter table public.profiles enable row level security;
alter table public.player_progress enable row level security;
alter table public.player_level_records enable row level security;
alter table public.player_inventory enable row level security;
alter table public.coin_transactions enable row level security;
alter table public.game_levels enable row level security;
alter table public.daily_reward_claims enable row level security;
alter table public.purchases enable row level security;
alter table public.entitlements enable row level security;
alter table public.leaderboard_scores enable row level security;
alter table public.analytics_events enable row level security;

revoke all on all tables in schema public from anon, authenticated;
grant usage on schema public to anon, authenticated;

grant select on public.game_levels to anon, authenticated;
grant select, insert, update on public.profiles to authenticated;
grant select on
  public.player_progress,
  public.player_level_records,
  public.player_inventory,
  public.coin_transactions,
  public.daily_reward_claims,
  public.purchases,
  public.entitlements,
  public.leaderboard_scores
  to authenticated;
grant select, insert on public.analytics_events to authenticated;

create policy profiles_select_own on public.profiles
  for select to authenticated
  using ((select auth.uid()) = user_id);

create policy profiles_insert_own on public.profiles
  for insert to authenticated
  with check ((select auth.uid()) = user_id);

create policy profiles_update_own on public.profiles
  for update to authenticated
  using ((select auth.uid()) = user_id)
  with check ((select auth.uid()) = user_id);

create policy player_progress_select_own on public.player_progress
  for select to authenticated
  using ((select auth.uid()) = user_id);

create policy player_level_records_select_own on public.player_level_records
  for select to authenticated
  using ((select auth.uid()) = user_id);

create policy player_inventory_select_own on public.player_inventory
  for select to authenticated
  using ((select auth.uid()) = user_id);

create policy coin_transactions_select_own on public.coin_transactions
  for select to authenticated
  using ((select auth.uid()) = user_id);

create policy game_levels_select_published on public.game_levels
  for select to anon, authenticated
  using (is_published = true);

create policy daily_reward_claims_select_own on public.daily_reward_claims
  for select to authenticated
  using ((select auth.uid()) = user_id);

create policy purchases_select_own on public.purchases
  for select to authenticated
  using ((select auth.uid()) = user_id);

create policy entitlements_select_own on public.entitlements
  for select to authenticated
  using ((select auth.uid()) = user_id);

create policy leaderboard_scores_select_authenticated on public.leaderboard_scores
  for select to authenticated
  using (true);

create policy analytics_events_select_own on public.analytics_events
  for select to authenticated
  using ((select auth.uid()) = user_id);

create policy analytics_events_insert_own on public.analytics_events
  for insert to authenticated
  with check ((select auth.uid()) = user_id);
