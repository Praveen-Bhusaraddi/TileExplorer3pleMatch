# Tile Explorer -- 3ple Match

## Product, Technical Architecture, Development Plan, and Google Antigravity Build Brief

**Document status:** Initial implementation specification\
**Target platforms:** Android and iOS\
**Engine:** Unity 6 + C#\
**Backend:** Supabase (PostgreSQL, Auth, Edge Functions, Storage as
needed)\
**Monetization:** AdMob + subscriptions + in-app purchases\
**Development model:** Solo developer, minimal initial budget

------------------------------------------------------------------------

# 1. Executive Summary

Tile Explorer -- 3ple Match is a portrait-oriented, 3D casual puzzle
game. Players tap accessible tiles on a layered board, place them into a
seven-slot tray, and clear groups of three identical tiles. Players win
by clearing the board and lose when the tray fills without a match.

The product will be free to download and use a hybrid monetization
model:

1.  **Advertising:** Optional rewarded ads and limited interstitial ads.
2.  **Subscription:** Tile Explorer Premium, offering continuing
    benefits.
3.  **One-time in-app purchases:** Coins, booster bundles, and permanent
    removal of forced ads.

The first release should validate the core game loop and retention
rather than maximize content volume. Build a polished prototype first,
then an MVP of approximately 30 curated levels across one or two worlds.
Expand only after playtesting.

## Product principles

-   The core game must be enjoyable without purchases or ads.
-   Do not interrupt active gameplay with ads.
-   Rewarded ads must always be optional and clearly disclose the
    reward.
-   Do not sell a subscription that only removes ads; provide recurring
    value.
-   Never trust the client to grant paid purchases, premium access, or
    valuable currency.
-   Support offline gameplay and safely synchronize progress when
    connected.
-   Build for both Android and iOS, but test iOS signing/building early
    because Unity iOS builds require macOS and Xcode.

------------------------------------------------------------------------

# 2. Product Definition

  -----------------------------------------------------------------------
  Attribute                           Decision
  ----------------------------------- -----------------------------------
  Product name                        Tile Explorer -- 3ple Match

  Genre                               Casual puzzle / triple tile
                                      matching

  Camera and orientation              Portrait; camera angle chosen
                                      through device testing

  Visual style                        Colourful, polished 3D

  Game mode                           Single-player

  Platforms                           Android and iOS

  Engine                              Unity 6, current stable release

  Language                            C#

  Render pipeline                     Universal Render Pipeline (URP)

  Backend                             Supabase

  Ads                                 Google AdMob

  Store purchases                     Unity IAP or a currently supported
                                      cross-platform purchase integration

  Analytics                           Unity Analytics or another selected
                                      analytics provider

  Crash reporting                     A Unity-compatible crash reporting
                                      provider

  Initial content target              30 curated levels; 1--2 worlds
  -----------------------------------------------------------------------

## Product vision

Create a polished triple-tile puzzle game that feels like an exploration
adventure. Players progress through themed worlds, earn rewards, unlock
cosmetic content, and encounter increasingly interesting board layouts
and mechanics.

## Initial world concepts

-   **Tropical Island:** fruit, flowers, shells, tropical objects.
-   **Snow Valley:** snowflakes, gifts, winter objects.
-   Later possibilities: Candy Kingdom, Jungle Quest, Ancient Temple,
    Ocean World.

Use original or properly licensed visual assets. Do not copy another
game's distinctive art, UI, levels, branding, or assets.

------------------------------------------------------------------------

# 3. Core Game Design

## 3.1 Core gameplay loop

1.  Load a level configuration.
2.  Generate or instantiate the configured layered board.
3.  Identify which tiles are currently accessible.
4.  Player taps an accessible tile.
5.  Move the tile into the bottom tray.
6.  Detect whether three identical tile types are present.
7.  If a triple exists, remove those three tile instances and play
    feedback animations.
8.  Continue until the board is cleared or the tray reaches its loss
    condition.
9.  Award the level reward once.
10. Save progress and offer the next level.

## 3.2 Core rules

  -----------------------------------------------------------------------
  Rule                                Initial specification
  ----------------------------------- -----------------------------------
  Match size                          Three identical tile types

  Tray capacity                       Seven slots

  Selection                           One accessible tile per tap

  Covered tiles                       Not selectable while blocked by
                                      tiles above

  Match resolution                    Automatic when three matching types
                                      are in tray

  Victory                             All required board tiles cleared

  Defeat                              Tray becomes full and no valid
                                      match resolves

  Hint                                Highlights a useful available move

  Undo                                Reverses the most recent valid
                                      selection, subject to game-state
                                      rules

  Shuffle                             Reorders eligible remaining tiles
                                      without creating an invalid state

  Hammer                              Removes a tile or performs a
                                      clearly defined special action
  -----------------------------------------------------------------------

The exact accessibility rule must be formalized for the chosen board
layout. A common approach is that a tile is blocked if another tile
overlaps it from above; side-blocking may also be used if the level
design requires it.

## 3.3 Board solvability

Board generation is a high-risk area. A naive random generator can
create unsolvable boards.

Requirements:

-   Each level must have a known valid solution or pass a reliable
    solvability validator.
-   Prefer curated level layouts and deterministic tile distributions
    for the first 30 levels.
-   Keep board geometry, tile identities, and solution validation
    separate.
-   Add automated tests for solvability, tile counts, accessibility, and
    win/loss conditions.
-   Do not claim a board is solvable based only on tile counts.
-   If using procedural generation later, generate a valid sequence
    first and derive a board from it, or use a solver to validate
    generated boards.

## 3.4 Difficulty progression

  Stage               Suggested levels Target difficulty
  ----------------- ------------------ ---------------------------------------------
  Beginner                       1--10 Teach selection, tray and matching
  Explorer                      11--20 Introduce layered layouts
  Adventurer                    21--30 More complex layouts and tile distributions
  Later expansion                  31+ New mechanics and worlds

The initial release target is 30 polished levels, not 100 unfinished
levels.

## 3.5 Boosters

  Booster   Behaviour                             Initial suggested cost
  --------- ----------------------------------- ------------------------
  Hint      Highlights a useful tile                            50 coins
  Undo      Reverses the last selection                         75 coins
  Shuffle   Reorders eligible remaining tiles                  100 coins
  Hammer    Removes one eligible tile                          125 coins

These prices are test values. Balance them through playtesting. Define
exactly how each booster interacts with the tray, board accessibility,
and solvability before implementation.

## 3.6 Required screens

-   Splash / initialization
-   Home
-   World / level map
-   Gameplay
-   Pause
-   Level complete
-   Level failed
-   Shop
-   Coin packs
-   Booster shop
-   Premium offer
-   Daily rewards
-   Settings
-   Profile / account
-   Restore purchases
-   Privacy policy and terms
-   Support / contact

------------------------------------------------------------------------

# 4. Recommended Technology Stack

## 4.1 Client

-   Unity 6, current stable release
-   C#
-   Universal Render Pipeline
-   Unity Input System
-   Unity UI and TextMeshPro
-   ScriptableObjects or JSON for local level definitions
-   Blender for custom 3D models
-   Git and GitHub for version control

Use mobile-friendly URP settings. Avoid HDRP. Use object pooling for
repeated tile objects and effects. Profile on physical devices.

## 4.2 Backend

Use Supabase for:

-   PostgreSQL database
-   Authentication
-   Row Level Security (RLS)
-   Edge Functions
-   Realtime only where justified
-   Storage only if user-generated or remotely hosted assets are needed

Official Unity quickstart:
https://supabase.com/docs/guides/getting-started/quickstarts/unity\
Supabase documentation: https://supabase.com/docs\
Supabase pricing: https://supabase.com/pricing

Use the current documented Supabase C# SDK and verify its Unity
compatibility before selecting package versions. Do not assume every
.NET library or package works on all Unity IL2CPP targets. Test Android
and iOS early.

## 4.3 Monetization

-   Google AdMob Unity plugin for ads.
-   Unity IAP or another maintained purchase layer for Google Play
    Billing and Apple StoreKit.
-   Verify current package versions, platform support, and store
    policies at implementation time.

AdMob Unity guide:
https://developers.google.com/admob/unity/quick-start\
Unity IAP documentation: https://docs.unity.com/en-us/iap\
Google Play Billing policy:
https://support.google.com/googleplay/android-developer/\
Apple App Store Review Guidelines:
https://developer.apple.com/app-store/review/guidelines/

## 4.4 Platform build requirements

-   Android: Android Build Support, SDK/NDK and OpenJDK modules through
    Unity Hub.
-   iOS: Unity iOS Build Support, macOS and Xcode for final build,
    signing and submission.
-   A Windows development machine can be used for most game development,
    but it cannot perform the standard local Xcode iOS build/signing
    workflow.

------------------------------------------------------------------------

# 5. High-Level Architecture

``` text
                         UNITY 6 GAME CLIENT
                 Android build        iOS build
                              |
        +---------------------+----------------------+
        |                     |                      |
   Gameplay Layer         UI Layer            Integration Layer
        |                     |                      |
   Board Manager          Screens               Supabase Client
   Tile Controller        HUD                   AdMob Adapter
   Match Manager           Shop                  IAP Adapter
   Tray Manager            Rewards               Analytics Adapter
   Level Manager           Settings              Crash Adapter
   Booster Manager         Profile
        |                     |                      |
        +---------------------+----------------------+
                              |
                     Local Persistence
                              |
                       Network Services
                              |
                SUPABASE PROJECT (SERVER SIDE)
        +---------------------+----------------------+
        |                     |                      |
    Auth Service         PostgreSQL             Edge Functions
        |                     |                      |
   User identity       Progress / inventory     Secure operations
                       Transactions              Purchase validation
                       Level metadata            Reward claims
                       Entitlements              Leaderboard writes
```

## Architecture principles

1.  Gameplay must not require an active internet connection.
2.  UI must not directly write privileged economy values to Supabase.
3.  Integrations should be hidden behind interfaces/adapters.
4.  Store purchases must be verified before entitlements are granted.
5.  Cloud operations must be idempotent where retries are possible.
6.  Use server timestamps for daily reward eligibility and subscription
    state.
7.  Use schema migrations and version control for database changes.
8.  Keep secrets out of the Unity client and source repository.

------------------------------------------------------------------------

# 6. Suggested Unity Project Structure

``` text
Assets/
  Art/
    Models/
    Materials/
    Textures/
    Animations/
    VFX/
  Audio/
    Music/
    SFX/
  Prefabs/
    Tiles/
    UI/
    Effects/
  Scenes/
    Bootstrap.unity
    MainMenu.unity
    LevelMap.unity
    Gameplay.unity
  Scripts/
    Core/
    Gameplay/
    Board/
    Tiles/
    Matching/
    Tray/
    Levels/
    Boosters/
    Economy/
    Persistence/
    UI/
    Monetization/
    Backend/
    Analytics/
    Utilities/
  Data/
    Levels/
    TileDefinitions/
    Economy/
  Tests/
    EditMode/
    PlayMode/
  Settings/
```

## Core classes / responsibilities

  Class or service           Responsibility
  -------------------------- ----------------------------------------------
  GameBootstrap              Initializes services and loads initial scene
  GameStateController        Controls high-level game states
  BoardManager               Builds and tracks board
  TileController             Tile presentation and input
  TileDefinition             Tile type metadata
  TileAccessibilityService   Determines selectable tiles
  MatchResolver              Resolves groups of three
  TrayManager                Tracks selected tile instances
  LevelManager               Loads levels and progression
  LevelValidator             Validates board and level configuration
  BoosterService             Executes booster effects
  EconomyService             Applies validated economy changes
  SaveService                Local save and migration
  CloudSyncService           Synchronizes user progress
  AdsService                 AdMob adapter
  PurchaseService            Store purchase adapter
  EntitlementService         Determines premium/ad-free access
  AnalyticsService           Emits product/gameplay events

Prefer interfaces such as `IAdsService`, `IPurchaseService`,
`IPlayerRepository`, and `IAnalyticsService` so gameplay code is not
tightly coupled to vendors.

------------------------------------------------------------------------

# 7. Supabase Database Design

Use UUID user IDs associated with Supabase Auth. Apply RLS to every
player-owned table.

Suggested logical schema:

## 7.1 Tables

### profiles

-   `user_id` UUID primary key, references `auth.users`
-   `display_name`
-   `avatar_id`
-   `created_at`
-   `updated_at`

### player_progress

-   `user_id` UUID primary key
-   `current_level`
-   `total_stars`
-   `highest_unlocked_level`
-   `updated_at`

### player_inventory

-   `user_id` UUID primary key
-   `coins` BIGINT, non-negative
-   booster quantities or a normalized inventory table
-   `updated_at`

### coin_transactions

-   `id` UUID primary key
-   `user_id`
-   `amount` signed integer
-   `reason`
-   `idempotency_key` unique
-   `created_at`
-   optional metadata JSONB

### game_levels

-   `level_id` integer primary key
-   `world_id`
-   `config_version`
-   `level_config` JSONB
-   `is_published`
-   `created_at`

### daily_reward_claims

-   `id` UUID primary key
-   `user_id`
-   `reward_day`
-   `claimed_at`
-   unique claim key / appropriate uniqueness constraint

### purchases

-   `id` UUID primary key
-   `user_id`
-   `store`
-   `product_id`
-   `store_transaction_id` unique
-   `verification_status`
-   `purchased_at`
-   `created_at`

### entitlements

-   `user_id`
-   `entitlement_id`
-   `status`
-   `valid_until`
-   `source`
-   `updated_at`

### leaderboard_scores

-   `id` UUID primary key
-   `user_id`
-   `season_id`
-   `score`
-   `created_at`

The final schema should be reviewed and normalized during
implementation. Avoid storing duplicate sources of truth without a clear
synchronization strategy.

## 7.2 RLS and security

-   Enable RLS on all player-specific tables.
-   Users can read and update only permitted fields belonging to their
    own profile.
-   Do not allow direct client updates to coin balances, purchase
    verification, subscription status, or trusted leaderboard scores.
-   Use Edge Functions or carefully secured database functions for
    privileged operations.
-   Never put a Supabase service-role/secret key in Unity.
-   The client may contain the Supabase publishable key, protected by
    RLS.
-   Validate all inputs on the server.
-   Rate-limit sensitive operations.
-   Use idempotency keys for reward claims and purchase processing.
-   Do not trust client-reported ad completion as proof of an ad
    impression unless the ad provider's supported server-side
    verification mechanism is implemented.

## 7.3 Edge Functions

Potential functions:

-   `claim-daily-reward`
-   `spend-coins`
-   `grant-game-reward`
-   `submit-level-result`
-   `verify-store-purchase`
-   `sync-entitlements`
-   `submit-leaderboard-score`

For Apple and Google purchases, implement the appropriate server-side
verification with each store's current APIs and notifications. Do not
accept a client-provided `isPremium: true` value as proof of
subscription.

For rewarded ads, use the ad provider's server-side verification feature
where available for valuable rewards. Prevent replay and duplicate
reward grants.

## 7.4 Local-first synchronization

-   Save gameplay progress locally so a player can play offline.
-   Use a versioned local save format.
-   Queue eligible sync operations while offline.
-   On reconnect, authenticate and reconcile progress using explicit
    conflict rules.
-   Do not blindly overwrite newer cloud data with an older local save.
-   Store purchase entitlements must be restored from store/backend
    verification, not inferred from local save data.

------------------------------------------------------------------------

# 8. Monetization Specification

## 8.1 Advertising

Use AdMob.

### Formats

  -----------------------------------------------------------------------
  Format                  Placement               Behaviour
  ----------------------- ----------------------- -----------------------
  Rewarded                Optional extra coins    Player chooses to watch

  Rewarded                Optional extra chance   Player chooses to watch

  Rewarded                Optional hint           Player chooses to watch

  Interstitial            Natural break after a   Limited frequency
                          level                   

  Banner                  Optional home/shop      Avoid clutter; test
                          placement               carefully
  -----------------------------------------------------------------------

### Initial test policy

-   No ads during active gameplay.
-   No forced ad before the first level.
-   Rewarded ads are opt-in and clearly state the reward.
-   Start interstitial testing at one ad every 3--4 completed levels,
    subject to policy and retention results.
-   Avoid showing an interstitial immediately after another full-screen
    ad.
-   Make frequency configurable remotely.
-   Implement consent and privacy requirements for relevant regions.
-   Use test ad unit IDs during development. Never click live ads during
    testing.

### Example reward values

-   Rewarded ad: 50 coins.
-   Optional rewarded hint: one hint.
-   Optional rewarded continuation: one continuation, subject to level
    rules.

These are balancing values, not guaranteed revenue assumptions.

## 8.2 Premium subscription

Working name: **Tile Explorer Plus**

Possible benefits:

-   Removes forced interstitial and banner ads.
-   Daily premium coins.
-   Exclusive tile skins.
-   Additional daily boosters.
-   Premium daily challenges.
-   Exclusive cosmetic themes.
-   Premium profile badge.

Illustrative initial India price tests:

  Plan        Suggested test price
  --------- ----------------------
  Monthly                      ₹59
  Annual                      ₹399

Actual products, regional pricing, taxes, introductory offers and store
terms must be configured in the relevant store consoles. Fetch displayed
prices from the stores rather than hardcoding them in the app.

Suggested product IDs:

-   `tile_explorer_premium_monthly`
-   `tile_explorer_premium_yearly`

Subscription requirements:

-   Clear benefits and renewal terms.
-   Store-managed billing.
-   Purchase verification.
-   Renewal and expiration handling.
-   Grace period / billing retry handling where applicable.
-   Cancellation state handling.
-   Restore purchases.
-   Cross-device entitlement synchronization.
-   Clear subscription management link.
-   Do not promise permanent benefits from a recurring subscription.

## 8.3 One-time purchases

Illustrative product catalogue:

  Product ID           Product                             Suggested test price
  -------------------- --------------------------------- ----------------------
  `coins_500`          500 coins                                            ₹29
  `coins_1500`         1,500 coins                                          ₹79
  `coins_4000`         4,000 coins                                         ₹149
  `coins_10000`        10,000 coins                                        ₹299
  `booster_pack`       Booster bundle                                       ₹49
  `ad_free_lifetime`   Permanent removal of forced ads                     ₹149

These are hypotheses to test, not market-validated prices. Product IDs
and prices must be configured in Google Play Console and App Store
Connect.

The lifetime ad-free product removes forced ads. It should not disable
rewarded ads that a player deliberately chooses to watch for a disclosed
reward.

## 8.4 Purchase security

-   Wait for a verified store purchase result before granting items.
-   Verify purchases server-side using the current Google Play and Apple
    verification mechanisms.
-   Deduplicate using store transaction identifiers.
-   Process subscription notifications and status changes.
-   Handle pending, cancelled, refunded, revoked and expired purchases.
-   Restore purchases on reinstall/device change.
-   Keep an auditable purchase ledger.
-   Never use a client-only Boolean as proof of paid access.

------------------------------------------------------------------------

# 9. Game Economy

Initial test values:

  Activity                           Reward
  ----------------------------- -----------
  Complete a level                 30 coins
  Three-star completion bonus      20 coins
  Daily login                      50 coins
  Daily challenge                 100 coins
  Rewarded ad                      50 coins
  First daily victory bonus        25 coins

Booster prices:

  Booster     Cost
  --------- ------
  Hint          50
  Undo          75
  Shuffle      100
  Hammer       125

Daily reward example:

  Day   Reward
  ----- --------------------------
  1     50 coins
  2     1 hint
  3     75 coins
  4     1 shuffle
  5     100 coins
  6     1 hammer
  7     250 coins + reward chest

Server-side validation should enforce reward eligibility and prevent
duplicate claims. Tune the economy after observing real player
behaviour.

------------------------------------------------------------------------

# 10. Analytics and Product Metrics

Track events such as:

-   `game_start`
-   `tutorial_started`
-   `tutorial_completed`
-   `level_start`
-   `level_complete`
-   `level_failed`
-   `booster_used`
-   `rewarded_ad_started`
-   `rewarded_ad_completed`
-   `interstitial_shown`
-   `shop_opened`
-   `purchase_started`
-   `purchase_success`
-   `subscription_started`
-   `subscription_cancelled`

Key metrics:

-   DAU and MAU
-   D1, D7 and D30 retention
-   Level completion and failure rates
-   Level abandonment
-   Average sessions per user
-   Average session duration
-   Rewarded ad opt-in and completion
-   Ad impressions per active user
-   ARPDAU and ARPPU
-   Purchase conversion
-   Subscription renewal and churn
-   Crash-free users and sessions

Do not optimize ad revenue in isolation. Monitor retention and session
quality when changing ad frequency.

------------------------------------------------------------------------

# 11. Development Roadmap

A 12-week MVP is an ambitious planning target for a solo developer.
Treat it as a sequence of milestones, not a guaranteed deadline. Extend
it if Unity learning, 3D production, purchase verification or iOS
testing takes longer.

## Weeks 1--2: Foundation

-   Install Unity Hub and a stable Unity 6 release.
-   Install Android build modules.
-   Create a URP project.
-   Configure portrait orientation and mobile settings.
-   Set up Git repository and ignore rules.
-   Create folders and bootstrap scene.
-   Create a basic 3D tile and camera.
-   Verify a development build on a physical Android device.

**Exit criteria:** A clean project builds and runs on Android.

## Weeks 3--4: Core gameplay

-   Tile selection and accessibility.
-   Seven-slot tray.
-   Triple-match resolution.
-   Board state tracking.
-   Win/loss conditions.
-   Basic undo, hint and shuffle.
-   Unit tests for matching and tray rules.

**Exit criteria:** A complete playable level works without backend or
monetization.

## Weeks 5--6: Levels and presentation

-   Curated board layouts.
-   Level configuration system.
-   Solvability validation.
-   Home screen and gameplay UI.
-   Win/loss screens.
-   Initial animations, sound and haptics.
-   First 10--30 levels.

**Exit criteria:** A small polished game loop can be playtested.

## Weeks 7--8: Persistence and backend

-   Supabase project setup.
-   Auth and guest/account-linking design.
-   Database migrations.
-   RLS policies.
-   Local versioned saves.
-   Cloud synchronization.
-   Secure reward operations.
-   Basic analytics.

**Exit criteria:** Player progress persists locally and synchronizes
safely when authenticated.

## Weeks 9--10: Monetization

-   AdMob test integration.
-   Rewarded ads.
-   Limited interstitials.
-   Store product catalogue.
-   Purchase flow and verification.
-   Premium entitlement lifecycle.
-   Lifetime ad-free entitlement.
-   Restore purchases and failure handling.

**Exit criteria:** Test purchases and ads work in store test
environments; no production ad clicks.

## Weeks 11--12: Cross-platform QA

-   iOS build and signing on macOS/Xcode.
-   Android device compatibility.
-   Performance profiling.
-   Offline and reconnect tests.
-   Purchase restoration tests.
-   Privacy and consent review.
-   Store listing assets.
-   Closed/internal beta.

**Exit criteria:** Release candidate passes functional, security,
privacy and store-policy checks.

------------------------------------------------------------------------

# 12. Testing Plan

## Gameplay tests

-   Triple match removes exactly three matching tile instances.
-   Non-matching selections remain in tray.
-   Tray never exceeds capacity.
-   Covered tiles cannot be selected.
-   Victory triggers once.
-   Defeat triggers once.
-   Undo restores the correct state.
-   Shuffle preserves valid tile counts and board rules.
-   Booster use cannot corrupt the board.
-   Every published level is solvable under its rules.

## Backend tests

-   RLS prevents one player reading another player's private data.
-   Unauthenticated requests cannot access protected records.
-   Client cannot arbitrarily increase coins.
-   Duplicate reward requests do not grant twice.
-   Duplicate purchase notifications do not grant twice.
-   Offline synchronization does not roll back newer cloud progress.
-   Expired/revoked subscriptions lose premium access.

## Platform tests

-   Android low/mid-range performance.
-   iPhone performance and safe areas.
-   App pause/resume.
-   Network loss and recovery.
-   App reinstall and restore purchases.
-   Different screen sizes and aspect ratios.
-   Audio focus and interruption.
-   Battery and thermal behaviour.

------------------------------------------------------------------------

# 13. Store Launch and Compliance

## Google Play

-   Developer account and app listing.
-   Package ID and signing configuration.
-   Internal testing and required testing tracks.
-   Store screenshots, icon and feature graphic.
-   Privacy policy.
-   Data Safety declaration.
-   Ads declaration.
-   Content rating.
-   Target audience declaration.
-   In-app products and subscriptions.
-   Account deletion requirements if account creation is supported.
-   Current Play Billing and user data policies.

## Apple App Store

-   Apple Developer Program membership.
-   App Store Connect record.
-   Bundle ID and signing.
-   TestFlight testing.
-   Screenshots and app metadata.
-   App Privacy disclosures.
-   Privacy policy.
-   StoreKit product setup.
-   Subscription group and review metadata.
-   Restore purchase flow.
-   Account deletion if accounts can be created.
-   App Tracking Transparency only where applicable.
-   Current App Review Guidelines.

## Privacy and advertising

-   Establish the intended age group before launch.
-   If children may be part of the target audience, review
    child-directed app and advertising requirements carefully.
-   Implement consent flows where required.
-   Disclose collected data accurately.
-   Do not collect unnecessary personal information.
-   Provide a privacy policy and support contact.
-   Follow applicable Indian privacy requirements and the relevant
    platform policies.

------------------------------------------------------------------------

# 14. Budget Guidance

Keep the first prototype inexpensive.

Potential costs:

-   Unity Personal: free if eligible under Unity's current eligibility
    terms.
-   Blender: free.
-   Visual Studio Community: free subject to its license.
-   GitHub: free tier available.
-   Supabase: free tier for development; production usage may require a
    paid plan.
-   AdMob: no upfront integration fee; revenue depends on ad delivery
    and demand.
-   Google Play developer registration: standard one-time fee, currently
    US\$25.
-   Apple Developer Program: standard annual fee, currently US\$99.
-   Art/audio assets: use original or properly licensed free assets
    initially.
-   iOS build access: budget for Mac access if no Mac is available.

Do not assume a free backend tier is suitable indefinitely. Monitor
database size, egress, function usage, backups and production
reliability.

------------------------------------------------------------------------

# 15. Key Risks and Mitigations

  -----------------------------------------------------------------------
  Risk                                Mitigation
  ----------------------------------- -----------------------------------
  Unsolvable boards                   Curated levels and automated
                                      solver/validator

  Repetitive gameplay                 New layouts, worlds and mechanics

  Excessive ads                       Remote configuration and retention
                                      monitoring

  Purchase fraud                      Server-side verification and
                                      idempotency

  Lost progress                       Versioned local saves and safe
                                      cloud sync

  Backend abuse                       RLS, rate limits and server-side
                                      validation

  Unity SDK incompatibility           Test package support on Android and
                                      iOS early

  iOS build delay                     Secure Mac/Xcode access in the
                                      first milestone

  High asset cost                     Prototype with simple original
                                      assets

  Scope creep                         Freeze MVP scope at 30 levels and
                                      essential systems
  -----------------------------------------------------------------------

------------------------------------------------------------------------

# 16. Immediate Build Order

Do not ask an AI coding agent to generate the entire game in one pass.
Work in small, testable milestones.

1.  Inspect the development environment and create a Unity project.
2.  Verify Android build.
3.  Create one tile prefab and a test board.
4.  Implement tile accessibility and selection.
5.  Implement tray and matching.
6.  Implement win/loss and tests.
7.  Implement level data and solvability validation.
8.  Build UI and the first playable levels.
9.  Add local persistence.
10. Add Supabase Auth, database, RLS and cloud sync.
11. Add ads.
12. Add purchases and server verification.
13. Add analytics and crash reporting.
14. Build, test and release on Android and iOS.

------------------------------------------------------------------------

# 17. Google Antigravity: Initial Master Prompt

Copy the following prompt into Google Antigravity as the first project
instruction.

------------------------------------------------------------------------

## MASTER PROMPT --- TILE EXPLORER

You are acting as a senior Unity 6 mobile game architect, C# gameplay
engineer, 3D casual-game developer, Supabase backend engineer, mobile
monetization engineer, and QA lead.

I want you to help me build a complete commercial-quality mobile game
called **Tile Explorer -- 3ple Match** for Android and iOS.

I am a solo developer with a minimal budget. I need you to build this
systematically, explain important decisions, write maintainable
production-quality code, and verify each milestone before moving
forward.

### A. Technology decisions

Use:

-   Unity 6, current stable release.
-   C#.
-   Universal Render Pipeline (URP).
-   Unity Input System.
-   Unity UI and TextMeshPro.
-   Blender-compatible 3D assets.
-   Supabase PostgreSQL and Supabase Auth.
-   Supabase Edge Functions for privileged backend operations.
-   Google AdMob for advertising.
-   Unity IAP or a currently maintained cross-platform store purchase
    integration.
-   Git for version control.

Target Android and iOS.

Do not introduce Firebase unless I explicitly request it or you identify
a specific requirement that Supabase cannot reasonably satisfy. Explain
that requirement before proposing another service.

Before installing packages, check their current documentation, Unity
version compatibility, Android compatibility, iOS/IL2CPP compatibility,
licenses and maintenance status. Never invent package APIs.

### B. Product requirements

The game is a colourful, polished 3D triple-tile puzzle game in portrait
orientation.

Gameplay:

1.  Generate or load a layered tile board.
2.  Player taps accessible tiles.
3.  Selected tiles move to a seven-slot bottom tray.
4.  Three identical tile types automatically match and disappear.
5.  Player wins when all required board tiles are cleared.
6.  Player loses when the tray fills and no match can resolve.
7.  Players earn coins and unlock subsequent levels.

Required boosters:

-   Hint.
-   Undo.
-   Shuffle.
-   Hammer.

Initial content:

-   30 curated levels.
-   15--20 tile types.
-   One or two initial worlds.
-   Beginner-to-advanced difficulty progression.

Design a polished, colourful 3D visual style with smooth animations,
clear feedback, attractive UI and mobile-friendly performance.

Do not copy protected artwork, levels, branding or UI from another game.

### C. Architecture requirements

Build a modular architecture with separate systems for:

-   Bootstrap and application state.
-   Board generation.
-   Tile accessibility.
-   Tile selection.
-   Tray management.
-   Triple matching.
-   Level management.
-   Level solvability validation.
-   Boosters.
-   Economy.
-   Local persistence.
-   Supabase authentication and data access.
-   Cloud synchronization.
-   Ads.
-   In-app purchases.
-   Subscription entitlements.
-   Analytics.
-   UI.

Use interfaces and dependency boundaries so that gameplay does not
directly depend on external SDKs.

Avoid giant manager classes, duplicated business logic, hardcoded level
data, unnecessary singletons, and tightly coupled scene scripts.

Use ScriptableObjects or versioned configuration files for level
definitions and local game configuration.

### D. Gameplay correctness

The game must have a reliable, testable board and matching engine.

Requirements:

-   A tile can only be selected when it is accessible.
-   Matching removes exactly three correct tile instances.
-   Tray capacity is strictly seven.
-   Win/loss state transitions happen exactly once.
-   Input is disabled during conflicting animations.
-   Undo and boosters cannot corrupt board state.
-   Level data is validated before gameplay.
-   Every published level must have a valid solution.
-   Use deterministic test cases for gameplay logic.
-   Keep core game logic testable without loading visual scenes wherever
    practical.

Do not implement random boards without solvability validation.

### E. Supabase requirements

Use Supabase for authentication and cloud persistence.

Design PostgreSQL tables for:

-   Profiles.
-   Player progress.
-   Player inventory.
-   Coin transaction ledger.
-   Level configurations.
-   Daily reward claims.
-   Purchases.
-   Entitlements.
-   Leaderboard scores.

Security requirements:

-   Enable RLS on player-specific tables.
-   Users can only access permitted data belonging to their own account.
-   Never put a Supabase service-role or secret key in the Unity client.
-   Never allow the client to directly grant itself coins, paid items,
    premium access or trusted scores.
-   Implement privileged actions through secure Edge Functions or
    equivalent server-side logic.
-   Use server-side validation and idempotency.
-   Implement safe offline-to-cloud synchronization.
-   Use versioned database migrations.
-   Do not expose sensitive transaction details to other players.

Use the currently supported Supabase C# SDK and validate it on both
target platforms.

### F. Monetization requirements

Implement three independent monetization channels.

**Advertisements**

-   Rewarded ads for optional coins, hints or extra chances.
-   Limited interstitials at natural breaks.
-   No ads during active gameplay.
-   No forced ad before the first level.
-   No duplicate full-screen ad interruptions.
-   Test ad IDs during development.
-   Consent and privacy requirements must be implemented appropriately.

**Subscription**

Working name: Tile Explorer Plus.

Benefits:

-   Removes forced interstitial and banner ads.
-   Daily premium coins.
-   Exclusive cosmetics.
-   Additional boosters.
-   Premium challenges.
-   Premium badge.

Illustrative test pricing:

-   Monthly: ₹59.
-   Annual: ₹399.

Fetch real product prices from the stores. Never hardcode store pricing
as authoritative.

**One-time purchases**

-   Coin packs.
-   Booster bundles.
-   Permanent ad-free upgrade.

Illustrative product IDs:

-   `tile_explorer_premium_monthly`
-   `tile_explorer_premium_yearly`
-   `coins_500`
-   `coins_1500`
-   `coins_4000`
-   `coins_10000`
-   `booster_pack`
-   `ad_free_lifetime`

Verify store purchases using supported platform/server verification.
Handle pending, successful, failed, cancelled, refunded, expired and
restored purchases.

Do not grant purchases merely because the client reports success without
the required verification.

### G. UI and user experience

Build these screens:

-   Home.
-   Level map.
-   Gameplay.
-   Pause.
-   Level completion.
-   Level failure.
-   Shop.
-   Booster store.
-   Premium offer.
-   Daily rewards.
-   Settings.
-   Player profile.
-   Restore purchases.
-   Privacy and support.

Use responsive layouts and safe areas for different Android and iPhone
screen sizes.

Provide clear visual hierarchy, touch-friendly buttons, readable
typography, accessible feedback and smooth transitions.

### H. Quality requirements

-   Profile performance on physical devices.
-   Use object pooling for repeated tile objects and effects.
-   Avoid unnecessary per-frame allocations.
-   Optimize models, textures, lighting and shaders.
-   Test offline operation.
-   Test app pause/resume.
-   Test purchase restoration.
-   Test cloud synchronization conflicts.
-   Write EditMode and PlayMode tests.
-   Keep logs useful and avoid logging secrets.
-   Document setup and configuration.

### I. How you must work

Work milestone by milestone.

For every milestone:

1.  Inspect the current project and environment first.
2.  Explain the intended architecture briefly.
3.  Create or modify the required files.
4.  Provide complete code, not disconnected fragments.
5.  Run available tests and builds.
6.  Inspect and fix errors.
7.  Summarize files created and changed.
8.  Explain how I can test the result in Unity.
9.  Identify any remaining limitations.
10. Wait for my approval before beginning the next major milestone.

Do not claim a feature is complete if it has not been implemented and
tested.

Do not overwrite existing work without inspecting it first.

Do not use placeholder implementations for security-sensitive purchase
verification, reward granting or cloud synchronization and describe them
as production-ready.

If a task requires a secret, developer account, API key, signing
certificate, store credential, paid service or manual console
configuration, explain exactly what I must do. Never invent credentials.

### J. First task --- Start with Milestone 1 only

Do not build the entire game immediately.

Start by:

1.  Inspecting the computer environment.
2.  Checking whether Unity Hub and Unity are installed.
3.  Checking available disk space and required platform tools.
4.  Identifying whether Android Build Support is installed.
5.  Identifying whether macOS/Xcode access is available for iOS builds.
6.  Recommending a suitable stable Unity 6 version.
7.  Creating a new Unity URP project named `TileExplorer`.
8.  Setting portrait orientation and mobile-friendly defaults.
9.  Creating the agreed folder structure.
10. Initializing Git and an appropriate `.gitignore`.
11. Creating a bootstrap scene.
12. Creating one basic 3D tile prefab and a test scene.
13. Building and running the project on Android if the environment
    supports it.

At the end, provide:

-   Project structure.
-   Unity version and installed modules.
-   Files created.
-   Build/test results.
-   Any errors or blockers.
-   Exact next steps for Milestone 2.

**Important: Start with environment inspection and Milestone 1. Do not
jump ahead to Supabase, AdMob, IAP, subscriptions or advanced game
features.**

------------------------------------------------------------------------

# 18. How to use this specification with Google Antigravity

1.  Create a new workspace for `TileExplorer`.
2.  Open the workspace in Google Antigravity.
3.  Save this document as `TILE_EXPLORER_MASTER_SPEC.md` in the project
    root.
4.  Paste the entire **Master Prompt** from Section 17 into the agent
    chat.
5.  Allow the agent to inspect the environment before making changes.
6.  Review its proposed plan and approve Milestone 1.
7.  Test the Unity project yourself before proceeding.
8.  Continue one milestone at a time.
9.  Commit working milestones to Git.
10. Keep credentials in local environment configuration or secure secret
    storage; never commit them.

Recommended root structure:

``` text
TileExplorer/
  TILE_EXPLORER_MASTER_SPEC.md
  README.md
  CHANGELOG.md
  .gitignore
  UnityProject/
  Supabase/
    migrations/
    functions/
    README.md
  Documentation/
    GAME_DESIGN_DOCUMENT.md
    DATABASE_SCHEMA.md
    MONETIZATION.md
    TEST_PLAN.md
    RELEASE_CHECKLIST.md
```

The Unity project and Supabase folder may be created separately. Do not
create empty or misleading files simply to match this structure; add
them when their content is ready.

## Final instruction

Treat this document as the product and engineering baseline. Where a
decision is not specified, choose the simplest secure and maintainable
solution, document the assumption, and ask before making a major product
or architecture change.
