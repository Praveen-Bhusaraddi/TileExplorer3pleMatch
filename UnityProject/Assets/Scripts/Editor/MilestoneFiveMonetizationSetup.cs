using System;
using TileExplorer.Backend;
using TileExplorer.Gameplay;
using TileExplorer.Monetization;
using TileExplorer.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TileExplorer.Editor
{
    /// <summary>
    /// Creates Milestone 5 assets (AdMobConfig.asset, StoreCatalog.asset), configures
    /// MonetizationCoordinator and TestAdOverlayView, upgrades MainMenu with Shop & Daily Rewards,
    /// upgrades Settings with privacy/consent toggle, and upgrades Gameplay OutcomeOverlay with optional rewarded ad buttons.
    /// </summary>
    public static class MilestoneFiveMonetizationSetup
    {
        public const string MonetizationFolderPath = "Assets/Data/Monetization";
        public const string AdMobConfigAssetPath = "Assets/Data/Monetization/AdMobConfig.asset";
        public const string StoreCatalogAssetPath = "Assets/Data/Monetization/StoreCatalog.asset";

        [MenuItem("TileExplorer/Milestone 5/Setup Monetization and Store")]
        public static void RunFromMenu()
        {
            ExecuteSetup();
        }

        public static void RunFromCli()
        {
            ExecuteSetup();
        }

        public static void ExecuteSetup()
        {
            MilestoneFourBackendSetup.ExecuteSetup();

            AdMobConfigSO adMobConfig = EnsureAdMobConfigAsset();
            StoreProductCatalogSO storeCatalog = EnsureStoreCatalogAsset();

            AttachMonetizationToBootstrap(adMobConfig, storeCatalog);
            UpgradeMainMenuWithShopAndDailyRewards(adMobConfig, storeCatalog);
            UpgradeGameplayOutcomeOverlayWithRewardedOptions();

            EditorSceneManager.OpenScene(MilestoneOneProjectSetup.BootstrapScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MilestoneFiveMonetizationSetup] Milestone 5 monetization configs, Shop, Daily Rewards, Test Ad Presenter, and Gameplay rewarded options completed cleanly.");
        }

        public static AdMobConfigSO EnsureAdMobConfigAsset()
        {
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Data");
            MilestoneTwoSandboxSetup.EnsureFolder(MonetizationFolderPath);

            AdMobConfigSO cfg = AssetDatabase.LoadAssetAtPath<AdMobConfigSO>(AdMobConfigAssetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<AdMobConfigSO>();
                AssetDatabase.CreateAsset(cfg, AdMobConfigAssetPath);
            }

            cfg.ConfigureDefaultsEditorOnly();
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        public static StoreProductCatalogSO EnsureStoreCatalogAsset()
        {
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Data");
            MilestoneTwoSandboxSetup.EnsureFolder(MonetizationFolderPath);

            StoreProductCatalogSO cat = AssetDatabase.LoadAssetAtPath<StoreProductCatalogSO>(StoreCatalogAssetPath);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<StoreProductCatalogSO>();
                AssetDatabase.CreateAsset(cat, StoreCatalogAssetPath);
            }

            cat.PopulateDefaultProducts();
            EditorUtility.SetDirty(cat);
            return cat;
        }

        private static void AttachMonetizationToBootstrap(AdMobConfigSO adConfig, StoreProductCatalogSO catalog)
        {
            Scene scene = EditorSceneManager.OpenScene(MilestoneOneProjectSetup.BootstrapScenePath, OpenSceneMode.Single);
            EnsureMonetizationCoordinatorObject(adConfig, catalog);
            EnsureTestAdOverlayObject();
            EditorSceneManager.SaveScene(scene, MilestoneOneProjectSetup.BootstrapScenePath);
        }

        private static void UpgradeMainMenuWithShopAndDailyRewards(AdMobConfigSO adConfig, StoreProductCatalogSO catalog)
        {
            Scene scene = EditorSceneManager.OpenScene(MilestoneThreeProjectSetup.MainMenuScenePath, OpenSceneMode.Single);
            EnsureMonetizationCoordinatorObject(adConfig, catalog);
            EnsureTestAdOverlayObject();

            MainMenuController menuController = Object.FindFirstObjectByType<MainMenuController>();
            if (menuController == null)
            {
                throw new InvalidOperationException("MainMenuController not found in MainMenu.unity.");
            }

            Transform safeRoot = menuController.transform.Find("SafeAreaRoot");
            if (safeRoot == null)
            {
                throw new InvalidOperationException("SafeAreaRoot not found under MainMenuCanvas.");
            }

            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>(MilestoneTwoSandboxSetup.RoundedCardSpritePath);
            TMP_FontAsset font = MilestoneTwoSandboxSetup.FindDefaultTmpFont();

            // Reposition bottom action dock cleanly above test banner (y 0.004..0.044)
            RepositionRect(safeRoot.Find("PlayButton"), new Vector2(0.12f, 0.255f), new Vector2(0.88f, 0.355f));
            RepositionRect(safeRoot.Find("LevelMapButton"), new Vector2(0.14f, 0.175f), new Vector2(0.86f, 0.242f));
            RepositionRect(safeRoot.Find("ProfileSyncButton"), new Vector2(0.16f, 0.052f), new Vector2(0.84f, 0.098f));

            Button shopBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "ShopButton", safeRoot,
                new Vector2(0.10f, 0.108f), new Vector2(0.49f, 0.164f),
                "Shop & Plus", new Color(0.82f, 0.50f, 0.16f, 1f), roundedCard, font, 28f);

            Button dailyBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "DailyRewardsButton", safeRoot,
                new Vector2(0.51f, 0.108f), new Vector2(0.90f, 0.164f),
                "Daily (Day 1!)", new Color(0.24f, 0.62f, 0.54f, 1f), roundedCard, font, 26f);

            UpgradeSettingsOverlayWithPrivacy(safeRoot, roundedCard, font);
            ShopModalView shopModal = CreateShopModal(safeRoot, roundedCard, font, catalog);
            DailyRewardsModalView dailyModal = CreateDailyRewardsModal(safeRoot, roundedCard, font);

            var menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("shopButton").objectReferenceValue = shopBtn;
            menuSo.FindProperty("dailyRewardsButton").objectReferenceValue = dailyBtn;
            menuSo.FindProperty("dailyRewardsButtonLabel").objectReferenceValue = dailyBtn.GetComponentInChildren<TMP_Text>();
            menuSo.FindProperty("shopModal").objectReferenceValue = shopModal;
            menuSo.FindProperty("dailyRewardsModal").objectReferenceValue = dailyModal;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MilestoneThreeProjectSetup.MainMenuScenePath);
        }

        private static void UpgradeSettingsOverlayWithPrivacy(Transform safeRoot, Sprite roundedCard, TMP_FontAsset font)
        {
            Transform overlay = safeRoot.Find("SettingsOverlay");
            if (overlay == null) return;

            SettingsModalView settingsModal = overlay.GetComponent<SettingsModalView>();
            Transform card = overlay.Find("SettingsCard");
            if (settingsModal == null || card == null) return;

            RepositionRect(card, new Vector2(0.08f, 0.20f), new Vector2(0.92f, 0.80f));
            RepositionRect(card.Find("SettingsTitle"), new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.96f));
            RepositionRect(card.Find("SoundToggleButton"), new Vector2(0.12f, 0.68f), new Vector2(0.88f, 0.80f));
            RepositionRect(card.Find("HapticsToggleButton"), new Vector2(0.12f, 0.54f), new Vector2(0.88f, 0.66f));
            RepositionRect(card.Find("ResetProgressButton"), new Vector2(0.12f, 0.40f), new Vector2(0.88f, 0.52f));
            RepositionRect(card.Find("CloseSettingsButton"), new Vector2(0.24f, 0.04f), new Vector2(0.76f, 0.14f));

            Button privacyBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "PrivacyConsentButton", card,
                new Vector2(0.12f, 0.26f), new Vector2(0.88f, 0.38f),
                "Ad Privacy Consent: Review / Off",
                new Color(0.26f, 0.42f, 0.62f, 1f), roundedCard, font, 24f);

            TMP_Text privacyInfo = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "PrivacyInfoLabel", card,
                new Vector2(0.08f, 0.155f), new Vector2(0.92f, 0.245f),
                "Tile Explorer Support & Privacy", 19f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.74f, 0.84f, 0.94f, 1f), font);

            var so = new SerializedObject(settingsModal);
            so.FindProperty("privacyConsentButton").objectReferenceValue = privacyBtn;
            so.FindProperty("privacyConsentLabel").objectReferenceValue = privacyBtn.GetComponentInChildren<TMP_Text>();
            so.FindProperty("privacyInfoLabel").objectReferenceValue = privacyInfo;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpgradeGameplayOutcomeOverlayWithRewardedOptions()
        {
            Scene scene = EditorSceneManager.OpenScene(MilestoneTwoSandboxSetup.GameplayScenePath, OpenSceneMode.Single);
            GameplayHudView hudView = Object.FindFirstObjectByType<GameplayHudView>();
            if (hudView == null)
            {
                throw new InvalidOperationException("GameplayHudView not found in Gameplay.unity.");
            }

            Transform safeRoot = hudView.transform.Find("SafeAreaRoot");
            Transform overlay = safeRoot != null ? safeRoot.Find("OutcomeOverlay") : null;
            Transform modalCard = overlay != null ? overlay.Find("OutcomeCard") : null;
            if (modalCard == null)
            {
                throw new InvalidOperationException("OutcomeCard not found in Gameplay.unity.");
            }

            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>(MilestoneTwoSandboxSetup.RoundedCardSpritePath);
            TMP_FontAsset font = MilestoneTwoSandboxSetup.FindDefaultTmpFont();

            RepositionRect(modalCard, new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.81f));
            RepositionRect(modalCard.Find("OutcomeTitle"), new Vector2(0.08f, 0.81f), new Vector2(0.92f, 0.95f));
            RepositionRect(modalCard.Find("OutcomeStars"), new Vector2(0.10f, 0.68f), new Vector2(0.90f, 0.80f));
            RepositionRect(modalCard.Find("OutcomeDetail"), new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.67f));
            RepositionRect(modalCard.Find("OutcomeReward"), new Vector2(0.12f, 0.46f), new Vector2(0.88f, 0.55f));
            RepositionRect(modalCard.Find("NextLevelButton"), new Vector2(0.12f, 0.33f), new Vector2(0.88f, 0.44f));
            RepositionRect(modalCard.Find("PlayAgainButton"), new Vector2(0.12f, 0.05f), new Vector2(0.48f, 0.145f));
            RepositionRect(modalCard.Find("OutcomeMapButton"), new Vector2(0.52f, 0.05f), new Vector2(0.88f, 0.145f));

            Button bonusCoinsBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "RewardedBonusCoinsButton", modalCard,
                new Vector2(0.12f, 0.21f), new Vector2(0.88f, 0.31f),
                "Watch Ad: +50 Bonus Coins",
                new Color(0.84f, 0.56f, 0.16f, 1f), roundedCard, font, 26f);

            Button continueAdBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "RewardedContinueButton", modalCard,
                new Vector2(0.12f, 0.33f), new Vector2(0.88f, 0.44f),
                "Extra Chance: Watch Ad (-1 Trio)",
                new Color(0.24f, 0.66f, 0.46f, 1f), roundedCard, font, 25f);

            TMP_Text feedbackLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "OutcomeAdFeedbackLabel", modalCard,
                new Vector2(0.08f, 0.15f), new Vector2(0.92f, 0.205f),
                string.Empty, 20f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.98f, 0.85f, 0.45f, 1f), font);

            bonusCoinsBtn.gameObject.SetActive(false);
            continueAdBtn.gameObject.SetActive(false);

            var hudSo = new SerializedObject(hudView);
            hudSo.FindProperty("rewardedBonusCoinsButton").objectReferenceValue = bonusCoinsBtn;
            hudSo.FindProperty("rewardedContinueButton").objectReferenceValue = continueAdBtn;
            hudSo.FindProperty("outcomeAdFeedbackLabel").objectReferenceValue = feedbackLabel;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MilestoneTwoSandboxSetup.GameplayScenePath);
        }

        private static MonetizationCoordinator EnsureMonetizationCoordinatorObject(AdMobConfigSO adConfig, StoreProductCatalogSO catalog)
        {
            MonetizationCoordinator existing = Object.FindFirstObjectByType<MonetizationCoordinator>();
            if (existing == null)
            {
                var go = new GameObject("[MonetizationCoordinator]");
                existing = go.AddComponent<MonetizationCoordinator>();
            }

            existing.ConfigureAssetsEditorOnly(adConfig, catalog);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        public static TestAdOverlayView EnsureTestAdOverlayObject()
        {
            TestAdOverlayView existing = Object.FindFirstObjectByType<TestAdOverlayView>(FindObjectsInactive.Include);
            if (existing != null)
            {
                return existing;
            }

            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>(MilestoneTwoSandboxSetup.RoundedCardSpritePath);
            TMP_FontAsset font = MilestoneTwoSandboxSetup.FindDefaultTmpFont();

            var canvasGo = new GameObject("[TestAdOverlayPresenter]");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            TestAdOverlayView view = canvasGo.AddComponent<TestAdOverlayView>();

            // Non-intrusive Home/Shop bottom test banner bar
            GameObject bannerBar = MilestoneTwoSandboxSetup.CreateUiPanel(
                "TestBannerRoot", canvasGo.transform,
                new Vector2(0.06f, 0.004f), new Vector2(0.94f, 0.044f),
                new Color(0.06f, 0.10f, 0.16f, 0.94f), roundedCard);
            TMP_Text bannerLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "TestBannerLabel", bannerBar.transform,
                new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f),
                "TEST BANNER AD", 20f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Color(0.78f, 0.90f, 1f, 1f), font);

            // Full-screen simulated AdMob test dialog
            GameObject fullModal = MilestoneTwoSandboxSetup.CreateUiPanel(
                "FullScreenTestAdModal", canvasGo.transform,
                Vector2.zero, Vector2.one,
                new Color(0.02f, 0.04f, 0.08f, 0.90f), null);
            GameObject adCard = MilestoneTwoSandboxSetup.CreateUiPanel(
                "AdCard", fullModal.transform,
                new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.72f),
                new Color(0.11f, 0.17f, 0.27f, 0.99f), roundedCard);

            TMP_Text modalTitle = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "AdTitle", adCard.transform,
                new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.94f),
                "AdMob Test Ad", 36f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, font);
            TMP_Text modalUnit = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "AdUnit", adCard.transform,
                new Vector2(0.06f, 0.64f), new Vector2(0.94f, 0.76f),
                "Test Unit: ca-app-pub-3940256099942544/...", 20f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.72f, 0.86f, 0.98f, 1f), font);
            TMP_Text modalDesc = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "AdDesc", adCard.transform,
                new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.62f),
                "Test ad simulation.", 25f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.96f, 0.85f, 0.45f, 1f), font);

            Button completeBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "CompleteAdButton", adCard.transform,
                new Vector2(0.10f, 0.23f), new Vector2(0.90f, 0.37f),
                "Simulate Ad Completed (Claim)", new Color(0.20f, 0.68f, 0.44f, 1f), roundedCard, font, 26f);
            Button skipBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "SkipAdButton", adCard.transform,
                new Vector2(0.14f, 0.06f), new Vector2(0.86f, 0.18f),
                "Close Early (No Reward)", new Color(0.55f, 0.28f, 0.30f, 1f), roundedCard, font, 24f);

            bannerBar.SetActive(false);
            fullModal.SetActive(false);

            var so = new SerializedObject(view);
            so.FindProperty("bannerRoot").objectReferenceValue = bannerBar;
            so.FindProperty("bannerUnitLabel").objectReferenceValue = bannerLabel;
            so.FindProperty("fullScreenModalRoot").objectReferenceValue = fullModal;
            so.FindProperty("modalTitleLabel").objectReferenceValue = modalTitle;
            so.FindProperty("modalUnitLabel").objectReferenceValue = modalUnit;
            so.FindProperty("modalDescriptionLabel").objectReferenceValue = modalDesc;
            so.FindProperty("completeAdButton").objectReferenceValue = completeBtn;
            so.FindProperty("completeAdButtonLabel").objectReferenceValue = completeBtn.GetComponentInChildren<TMP_Text>();
            so.FindProperty("skipAdButton").objectReferenceValue = skipBtn;
            so.FindProperty("skipAdButtonLabel").objectReferenceValue = skipBtn.GetComponentInChildren<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        private static ShopModalView CreateShopModal(
            Transform safeRoot,
            Sprite roundedCard,
            TMP_FontAsset font,
            StoreProductCatalogSO catalog)
        {
            GameObject overlay = MilestoneTwoSandboxSetup.CreateUiPanel(
                "ShopOverlay", safeRoot,
                Vector2.zero, Vector2.one,
                new Color(0.03f, 0.06f, 0.11f, 0.86f), null);
            ShopModalView shopView = overlay.AddComponent<ShopModalView>();

            GameObject card = MilestoneTwoSandboxSetup.CreateUiPanel(
                "ShopCard", overlay.transform,
                new Vector2(0.04f, 0.07f), new Vector2(0.96f, 0.93f),
                new Color(0.10f, 0.16f, 0.25f, 0.99f), roundedCard);

            MilestoneTwoSandboxSetup.CreateTmpLabel(
                "ShopTitle", card.transform,
                new Vector2(0.06f, 0.91f), new Vector2(0.94f, 0.98f),
                "Tile Explorer Shop", 42f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, font);

            TMP_Text balancesLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "ShopBalancesLabel", card.transform,
                new Vector2(0.04f, 0.855f), new Vector2(0.96f, 0.905f),
                "Coins: 100 | Boosters: 3H 3U 2S 1M", 23f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Color(0.98f, 0.82f, 0.26f, 1f), font);

            TMP_Text entitlementLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "EntitlementStatusLabel", card.transform,
                new Vector2(0.04f, 0.81f), new Vector2(0.96f, 0.855f),
                "Standard Account", 20f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.74f, 0.88f, 1f, 1f), font);

            Button watchAdBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "WatchRewardedAdButton", card.transform,
                new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.80f),
                "Free Rewarded Ad: +50 Coins",
                new Color(0.22f, 0.62f, 0.44f, 1f), roundedCard, font, 25f);

            // Booster Store Refills (Spend Coins)
            MilestoneTwoSandboxSetup.CreateTmpLabel(
                "BoosterSectionLabel", card.transform,
                new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.735f),
                "Booster Refills (Spend Coins)", 20f, FontStyles.Bold,
                TextAlignmentOptions.Left, new Color(0.76f, 0.86f, 0.96f, 1f), font);

            Button buyHintBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyHintButton", card.transform, new Vector2(0.04f, 0.635f), new Vector2(0.265f, 0.695f),
                "+1 Hint\n50c", new Color(0.84f, 0.58f, 0.16f, 1f), roundedCard, font, 19f);
            Button buyUndoBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyUndoButton", card.transform, new Vector2(0.275f, 0.635f), new Vector2(0.50f, 0.695f),
                "+1 Undo\n75c", new Color(0.22f, 0.56f, 0.78f, 1f), roundedCard, font, 19f);
            Button buyShuffleBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyShuffleButton", card.transform, new Vector2(0.51f, 0.635f), new Vector2(0.735f, 0.695f),
                "+1 Shuffle\n100c", new Color(0.24f, 0.66f, 0.48f, 1f), roundedCard, font, 18f);
            Button buyHammerBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyHammerButton", card.transform, new Vector2(0.745f, 0.635f), new Vector2(0.96f, 0.695f),
                "+1 Hammer\n125c", new Color(0.78f, 0.30f, 0.28f, 1f), roundedCard, font, 18f);

            // Premium & Ad-Free SKUs
            MilestoneTwoSandboxSetup.CreateTmpLabel(
                "PremiumSectionLabel", card.transform,
                new Vector2(0.06f, 0.595f), new Vector2(0.94f, 0.63f),
                "Ad-Free & Tile Explorer Plus (Store Verified)", 20f, FontStyles.Bold,
                TextAlignmentOptions.Left, new Color(0.98f, 0.80f, 0.34f, 1f), font);

            Button adFreeBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyAdFreeButton", card.transform, new Vector2(0.05f, 0.525f), new Vector2(0.95f, 0.59f),
                "Remove Forced Ads — INR 149", new Color(0.54f, 0.34f, 0.74f, 1f), roundedCard, font, 22f);
            Button plusMonthBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyPlusMonthlyButton", card.transform, new Vector2(0.05f, 0.455f), new Vector2(0.49f, 0.518f),
                "Plus Monthly — INR 59/mo", new Color(0.20f, 0.46f, 0.76f, 1f), roundedCard, font, 20f);
            Button plusYearBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyPlusYearlyButton", card.transform, new Vector2(0.51f, 0.455f), new Vector2(0.95f, 0.518f),
                "Plus Annual — INR 399/yr", new Color(0.20f, 0.58f, 0.68f, 1f), roundedCard, font, 20f);

            // Coin Packs & Bundle SKUs
            MilestoneTwoSandboxSetup.CreateTmpLabel(
                "PacksSectionLabel", card.transform,
                new Vector2(0.06f, 0.415f), new Vector2(0.94f, 0.45f),
                "Coin Packs & Bundles", 20f, FontStyles.Bold,
                TextAlignmentOptions.Left, new Color(0.76f, 0.86f, 0.96f, 1f), font);

            Button coins500Btn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyCoins500Button", card.transform, new Vector2(0.05f, 0.345f), new Vector2(0.49f, 0.41f),
                "500 Coins — INR 29", new Color(0.18f, 0.34f, 0.54f, 1f), roundedCard, font, 20f);
            Button coins1500Btn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyCoins1500Button", card.transform, new Vector2(0.51f, 0.345f), new Vector2(0.95f, 0.41f),
                "1,500 Coins — INR 79", new Color(0.18f, 0.34f, 0.54f, 1f), roundedCard, font, 20f);
            Button coins4000Btn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyCoins4000Button", card.transform, new Vector2(0.05f, 0.275f), new Vector2(0.49f, 0.34f),
                "4,000 Coins — INR 149", new Color(0.18f, 0.34f, 0.54f, 1f), roundedCard, font, 20f);
            Button coins10000Btn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyCoins10000Button", card.transform, new Vector2(0.51f, 0.275f), new Vector2(0.95f, 0.34f),
                "10,000 Coins — INR 299", new Color(0.18f, 0.34f, 0.54f, 1f), roundedCard, font, 20f);
            Button bundleBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyBoosterPackButton", card.transform, new Vector2(0.05f, 0.205f), new Vector2(0.95f, 0.268f),
                "Booster Bundle (5H/5U/3S/2M + 250c) — INR 49", new Color(0.76f, 0.46f, 0.16f, 1f), roundedCard, font, 21f);

            TMP_Text feedbackLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "ShopFeedbackLabel", card.transform,
                new Vector2(0.05f, 0.115f), new Vector2(0.95f, 0.195f),
                "Placeholder store pricing shown until store loads.", 19f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.98f, 0.84f, 0.42f, 1f), font);

            Button restoreBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "RestorePurchasesButton", card.transform, new Vector2(0.05f, 0.025f), new Vector2(0.60f, 0.105f),
                "Restore Purchases", new Color(0.24f, 0.42f, 0.62f, 1f), roundedCard, font, 24f);
            Button closeBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "CloseShopButton", card.transform, new Vector2(0.62f, 0.025f), new Vector2(0.95f, 0.105f),
                "Close", new Color(0.28f, 0.35f, 0.46f, 1f), roundedCard, font, 26f);

            overlay.SetActive(false);

            (string id, Button btn)[] skuBindings =
            {
                (StoreProductCatalogSO.AdFreeLifetimeId, adFreeBtn),
                (StoreProductCatalogSO.PremiumMonthlyId, plusMonthBtn),
                (StoreProductCatalogSO.PremiumYearlyId, plusYearBtn),
                (StoreProductCatalogSO.Coins500Id, coins500Btn),
                (StoreProductCatalogSO.Coins1500Id, coins1500Btn),
                (StoreProductCatalogSO.Coins4000Id, coins4000Btn),
                (StoreProductCatalogSO.Coins10000Id, coins10000Btn),
                (StoreProductCatalogSO.BoosterPackId, bundleBtn)
            };

            var so = new SerializedObject(shopView);
            so.FindProperty("modalRoot").objectReferenceValue = overlay;
            so.FindProperty("balancesLabel").objectReferenceValue = balancesLabel;
            so.FindProperty("entitlementStatusLabel").objectReferenceValue = entitlementLabel;
            so.FindProperty("storeFeedbackLabel").objectReferenceValue = feedbackLabel;
            so.FindProperty("watchRewardedAdButton").objectReferenceValue = watchAdBtn;
            so.FindProperty("buyHintButton").objectReferenceValue = buyHintBtn;
            so.FindProperty("buyUndoButton").objectReferenceValue = buyUndoBtn;
            so.FindProperty("buyShuffleButton").objectReferenceValue = buyShuffleBtn;
            so.FindProperty("buyHammerButton").objectReferenceValue = buyHammerBtn;
            so.FindProperty("restorePurchasesButton").objectReferenceValue = restoreBtn;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;

            SerializedProperty listProp = so.FindProperty("productButtons");
            listProp.arraySize = skuBindings.Length;
            for (int i = 0; i < skuBindings.Length; i++)
            {
                SerializedProperty elem = listProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("productId").stringValue = skuBindings[i].id;
                elem.FindPropertyRelative("button").objectReferenceValue = skuBindings[i].btn;
                elem.FindPropertyRelative("buttonLabel").objectReferenceValue = skuBindings[i].btn.GetComponentInChildren<TMP_Text>();
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return shopView;
        }

        private static DailyRewardsModalView CreateDailyRewardsModal(
            Transform safeRoot,
            Sprite roundedCard,
            TMP_FontAsset font)
        {
            GameObject overlay = MilestoneTwoSandboxSetup.CreateUiPanel(
                "DailyRewardsOverlay", safeRoot,
                Vector2.zero, Vector2.one,
                new Color(0.03f, 0.06f, 0.11f, 0.86f), null);
            DailyRewardsModalView dailyView = overlay.AddComponent<DailyRewardsModalView>();

            GameObject card = MilestoneTwoSandboxSetup.CreateUiPanel(
                "DailyRewardsCard", overlay.transform,
                new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.82f),
                new Color(0.10f, 0.16f, 0.25f, 0.99f), roundedCard);

            MilestoneTwoSandboxSetup.CreateTmpLabel(
                "DailyTitle", card.transform,
                new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.97f),
                "7-Day Daily Rewards", 40f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, font);

            TMP_Text headerLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "DailyHeaderLabel", card.transform,
                new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.875f),
                "Day 1 Ready to Claim!", 25f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Color(0.98f, 0.82f, 0.26f, 1f), font);

            var slotLabels = new TMP_Text[7];
            var slotBgs = new Image[7];

            for (int day = 0; day < 7; day++)
            {
                Vector2 minAnchor;
                Vector2 maxAnchor;
                if (day < 4)
                {
                    float w = 0.21f;
                    float x0 = 0.05f + day * 0.23f;
                    minAnchor = new Vector2(x0, 0.56f);
                    maxAnchor = new Vector2(x0 + w, 0.77f);
                }
                else if (day < 6)
                {
                    int col = day - 4;
                    float x0 = 0.05f + col * 0.23f;
                    minAnchor = new Vector2(x0, 0.33f);
                    maxAnchor = new Vector2(x0 + 0.21f, 0.53f);
                }
                else
                {
                    minAnchor = new Vector2(0.51f, 0.33f);
                    maxAnchor = new Vector2(0.95f, 0.53f);
                }

                GameObject slot = MilestoneTwoSandboxSetup.CreateUiPanel(
                    $"DaySlot_{day + 1}", card.transform, minAnchor, maxAnchor,
                    new Color(0.16f, 0.24f, 0.36f, 1f), roundedCard);
                slotBgs[day] = slot.GetComponent<Image>();
                slotLabels[day] = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "Label", slot.transform,
                    new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f),
                    $"Day {day + 1}", 20f, FontStyles.Bold,
                    TextAlignmentOptions.Center, Color.white, font);
            }

            Button claimBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "ClaimDailyButton", card.transform,
                new Vector2(0.10f, 0.19f), new Vector2(0.90f, 0.295f),
                "Claim Day 1", new Color(0.22f, 0.68f, 0.44f, 1f), roundedCard, font, 30f);

            TMP_Text feedbackLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "DailyFeedbackLabel", card.transform,
                new Vector2(0.08f, 0.125f), new Vector2(0.92f, 0.185f),
                string.Empty, 20f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.98f, 0.84f, 0.42f, 1f), font);

            Button closeBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "CloseDailyButton", card.transform,
                new Vector2(0.26f, 0.03f), new Vector2(0.74f, 0.115f),
                "Close", new Color(0.28f, 0.35f, 0.46f, 1f), roundedCard, font, 26f);

            overlay.SetActive(false);

            var so = new SerializedObject(dailyView);
            so.FindProperty("modalRoot").objectReferenceValue = overlay;
            so.FindProperty("statusHeaderLabel").objectReferenceValue = headerLabel;
            so.FindProperty("claimButton").objectReferenceValue = claimBtn;
            so.FindProperty("claimButtonLabel").objectReferenceValue = claimBtn.GetComponentInChildren<TMP_Text>();
            so.FindProperty("feedbackLabel").objectReferenceValue = feedbackLabel;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;

            SerializedProperty labelsProp = so.FindProperty("daySlotLabels");
            SerializedProperty bgsProp = so.FindProperty("daySlotBackgrounds");
            labelsProp.arraySize = 7;
            bgsProp.arraySize = 7;
            for (int i = 0; i < 7; i++)
            {
                labelsProp.GetArrayElementAtIndex(i).objectReferenceValue = slotLabels[i];
                bgsProp.GetArrayElementAtIndex(i).objectReferenceValue = slotBgs[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return dailyView;
        }

        private static void RepositionRect(Transform target, Vector2 anchorMin, Vector2 anchorMax)
        {
            if (target == null) return;
            RectTransform rect = target.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
