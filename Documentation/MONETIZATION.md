# Tile Explorer -- Monetization, AdMob & Store Verification Guide

## 1. Advertising Policy & AdMob Test IDs

Tile Explorer uses Google AdMob abstractions (`TileExplorer.Monetization.AdManager` + `AdMobConfigSO`) enforcing strict player-friendly policies:

- **Zero forced ads during active gameplay** (`GameplaySceneController` explicitly hides banners on scene entry).
- **Zero forced ads before/after Level 1** (`MinimumLevelForInterstitial = 2`, default `InterstitialIntervalLevels = 3`).
- **Cooldown guard:** No interstitial is shown within `60s` of completing a rewarded ad or another full-screen ad.
- **Entitlement respect:** `ad_free_lifetime` and active `Tile Explorer Plus` remove **forced interstitials and banners**, while **preserving optional opt-in rewarded ads**.
- **Test IDs Only During Development:** [AdMobConfig.asset](../UnityProject/Assets/Data/Monetization/AdMobConfig.asset) is locked to official Google Mobile Ads test IDs (`useTestAdsOnly = true`):
  - **Android App ID (test):** `ca-app-pub-3940256099942544~3347511713`
  - **Android Banner (test):** `ca-app-pub-3940256099942544/6300978111`
  - **Android Interstitial (test):** `ca-app-pub-3940256099942544/1033173712`
  - **Android Rewarded (test):** `ca-app-pub-3940256099942544/5224354917`
  - **iOS App ID (test):** `ca-app-pub-3940256099942544~1458002511`
  - **iOS Banner (test):** `ca-app-pub-3940256099942544/2934735716`
  - **iOS Interstitial (test):** `ca-app-pub-3940256099942544/4411468910`
  - **iOS Rewarded (test):** `ca-app-pub-3940256099942544/1712485313`

### Attaching the Native Google Mobile Ads Unity Plugin (Pre-Release Step)
Before native Android/iOS live test ads:
1. Download the current `GoogleMobileAds-v*.unitypackage` release from the official `googleads/googleads-mobile-unity` repository.
2. Import into `UnityProject/` and set your AdMob Test/App ID in `Assets -> Google Mobile Ads -> Settings`.
3. Add a native `IAdPresenter` implementation calling `MobileAds.Initialize`, `BannerView`, `InterstitialAd`, and `RewardedAd`, and register it via `MonetizationCoordinator.Current.SetAdPresenter(...)` under `#if GOOGLE_MOBILE_ADS` instead of `TestAdOverlayView`.
4. Configure UMP (User Messaging Platform) GDPR/consent popup and bind it cleanly to `AdManager.SetPrivacyConsent(...)`.

---

## 2. Store Product Catalog (`StoreCatalog.asset`)

| Product ID | Kind | Reward / Entitlement | Fallback Placeholder Price |
| --- | --- | --- | --- |
| `coins_500` | Consumable | 500 coins | INR 29 |
| `coins_1500` | Consumable | 1,500 coins | INR 79 |
| `coins_4000` | Consumable | 4,000 coins | INR 149 |
| `coins_10000` | Consumable | 10,000 coins | INR 299 |
| `booster_pack` | Consumable | +5 Hint, +5 Undo, +3 Shuffle, +2 Hammer, +250 coins | INR 49 |
| `ad_free_lifetime` | Non-Consumable | Permanent `remove_ads` entitlement | INR 149 |
| `tile_explorer_premium_monthly` | Subscription | `premium_plus` (30d) + 200 bonus coins | INR 59/mo |
| `tile_explorer_premium_yearly` | Subscription | `premium_plus` (365d) + 500 bonus coins | INR 399/yr |

**Store Pricing Rule:** Placeholder INR labels in `StoreCatalog.asset` are displayed only before store SDK initialization. Production release builds must fetch localized regional prices from Google Play Billing (`com.unity.purchasing`) / Apple StoreKit 2.

---

## 3. Server-Side Purchase Verification & Entitlement Security

- Client checkout (`IStoreClientAdapter`) NEVER grants coins or paid entitlements directly.
- Every purchase sends `{ store, productId, storeTransactionId, purchaseToken }` to the Supabase `verify-purchase` Edge Function (`JWT` verified).
- Postgres RPC `server_verify_store_purchase`:
  - Deduplicates globally by unique `store_transaction_id` (prevents replay/duplicate grants).
  - Binds each transaction to a single `user_id`.
  - Records auditable rows in `public.purchases` and `public.coin_transactions`.
- Postgres RPC `server_update_purchase_status` & `server_get_monetization_state`:
  - Immediately revoke `remove_ads` / `premium_plus` on refunds/chargebacks (`refunded`/`rejected`) and expire timed subscriptions when `valid_until <= now()`.
- **Production Secrets Required:** Set `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` (Android Play Developer API) and `APPLE_SERVER_API_KEY` / `APPLE_APP_STORE_SHARED_SECRET` (App Store Server API) on Supabase before live payments; otherwise `verify-purchase` refuses unverified receipts (`503 store_verification_not_configured`).

---

## 4. Daily Login Rewards (7-Day Cycle)

| Day | Reward |
| --- | --- |
| 1 | 50 Coins |
| 2 | 1 Hint |
| 3 | 75 Coins |
| 4 | 1 Shuffle |
| 5 | 100 Coins |
| 6 | 1 Hammer |
| 7 | 250 Coins Chest |

Claims work offline locally (`LocalSaveService.TryClaimDailyRewardOffline`) and reconcile idempotently on cloud sync with server UTC date validation (`server_claim_daily_reward`).
