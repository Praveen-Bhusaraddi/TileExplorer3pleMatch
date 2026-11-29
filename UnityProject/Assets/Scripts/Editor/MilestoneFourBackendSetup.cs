using System;
using TileExplorer.Backend;
using TileExplorer.Economy;
using TileExplorer.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TileExplorer.Editor
{
    /// <summary>
    /// Creates Milestone 4 configuration assets (client-safe SupabaseConfigSO + EconomyConfigSO),
    /// enables Android Internet permission, attaches CloudRuntimeCoordinator to Bootstrap & MainMenu,
    /// and adds the portrait ProfileModalView overlay to MainMenu.unity.
    /// </summary>
    public static class MilestoneFourBackendSetup
    {
        public const string ConfigFolderPath = "Assets/Data/Config";
        public const string EconomyFolderPath = "Assets/Data/Economy";
        public const string SupabaseConfigAssetPath = "Assets/Data/Config/SupabaseConfig.asset";
        public const string EconomyConfigAssetPath = "Assets/Data/Economy/EconomyConfig.asset";

        // Public client-safe values only (never embed service_role or sb_secret keys here)
        public const string DefaultSupabaseUrl = "https://nhyxxhqylcixbiewwxte.supabase.co";
        public const string DefaultPublishableKey = "sb_publishable_p5w7Kt0OCYnvYnbSJmTu5Q_SaN29z-7";

        [MenuItem("TileExplorer/Milestone 4/Setup Backend and Persistence")]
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
            MilestoneThreeProjectSetup.ExecuteSetup();

            PlayerSettings.Android.forceInternetPermission = true;

            SupabaseConfigSO supabaseConfig = EnsureSupabaseConfigAsset();
            EconomyConfigSO economyConfig = EnsureEconomyConfigAsset();

            AttachCoordinatorToBootstrapScene(supabaseConfig, economyConfig);
            UpgradeMainMenuWithProfileAndCoordinator(supabaseConfig, economyConfig);

            // Leave Bootstrap open as default entry scene in Editor
            EditorSceneManager.OpenScene(MilestoneOneProjectSetup.BootstrapScenePath, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MilestoneFourBackendSetup] Milestone 4 backend config, Android Internet permission, coordinator, and Profile UI setup completed cleanly.");
        }

        public static SupabaseConfigSO EnsureSupabaseConfigAsset()
        {
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Data");
            MilestoneTwoSandboxSetup.EnsureFolder(ConfigFolderPath);

            SupabaseConfigSO config = AssetDatabase.LoadAssetAtPath<SupabaseConfigSO>(SupabaseConfigAssetPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SupabaseConfigSO>();
                AssetDatabase.CreateAsset(config, SupabaseConfigAssetPath);
            }

            config.ConfigureEditorData(DefaultSupabaseUrl, DefaultPublishableKey);
            EditorUtility.SetDirty(config);
            return config;
        }

        public static EconomyConfigSO EnsureEconomyConfigAsset()
        {
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Data");
            MilestoneTwoSandboxSetup.EnsureFolder(EconomyFolderPath);

            EconomyConfigSO config = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(EconomyConfigAssetPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<EconomyConfigSO>();
                AssetDatabase.CreateAsset(config, EconomyConfigAssetPath);
            }

            EditorUtility.SetDirty(config);
            return config;
        }

        private static void AttachCoordinatorToBootstrapScene(SupabaseConfigSO supabaseConfig, EconomyConfigSO economyConfig)
        {
            Scene scene = EditorSceneManager.OpenScene(MilestoneOneProjectSetup.BootstrapScenePath, OpenSceneMode.Single);
            EnsureCoordinatorObject(supabaseConfig, economyConfig);
            EditorSceneManager.SaveScene(scene, MilestoneOneProjectSetup.BootstrapScenePath);
        }

        private static void UpgradeMainMenuWithProfileAndCoordinator(SupabaseConfigSO supabaseConfig, EconomyConfigSO economyConfig)
        {
            Scene scene = EditorSceneManager.OpenScene(MilestoneThreeProjectSetup.MainMenuScenePath, OpenSceneMode.Single);
            EnsureCoordinatorObject(supabaseConfig, economyConfig);

            MainMenuController menuController = UnityEngine.Object.FindFirstObjectByType<MainMenuController>();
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

            Button profileButton = MilestoneTwoSandboxSetup.CreateUiButton(
                "ProfileSyncButton",
                safeRoot,
                new Vector2(0.18f, 0.022f),
                new Vector2(0.82f, 0.084f),
                "Explorer • Profile & Cloud",
                new Color(0.17f, 0.27f, 0.42f, 0.96f),
                roundedCard,
                font,
                28f);

            ProfileModalView profileModal = CreateProfileModal(safeRoot, roundedCard, font);

            var menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("profileButton").objectReferenceValue = profileButton;
            menuSo.FindProperty("profileButtonLabel").objectReferenceValue = profileButton.GetComponentInChildren<TMP_Text>();
            menuSo.FindProperty("profileModal").objectReferenceValue = profileModal;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            if (menuSo.FindProperty("profileModal").objectReferenceValue == null)
            {
                throw new InvalidOperationException("Failed to bind MainMenuController.profileModal.");
            }

            EditorSceneManager.SaveScene(scene, MilestoneThreeProjectSetup.MainMenuScenePath);
        }

        private static CloudRuntimeCoordinator EnsureCoordinatorObject(SupabaseConfigSO supabaseConfig, EconomyConfigSO economyConfig)
        {
            CloudRuntimeCoordinator existing = UnityEngine.Object.FindFirstObjectByType<CloudRuntimeCoordinator>();
            if (existing == null)
            {
                var go = new GameObject("[CloudRuntimeCoordinator]");
                existing = go.AddComponent<CloudRuntimeCoordinator>();
            }

            existing.ConfigureAssetsEditorOnly(supabaseConfig, economyConfig);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static ProfileModalView CreateProfileModal(Transform safeRoot, Sprite roundedCard, TMP_FontAsset font)
        {
            var overlay = new GameObject("ProfileOverlay");
            overlay.transform.SetParent(safeRoot, false);
            RectTransform overlayRect = overlay.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            Image backdrop = overlay.AddComponent<Image>();
            backdrop.color = new Color(0.03f, 0.06f, 0.11f, 0.84f);

            ProfileModalView modalView = overlay.AddComponent<ProfileModalView>();

            GameObject card = MilestoneTwoSandboxSetup.CreateUiPanel(
                "ProfileCard",
                overlay.transform,
                new Vector2(0.06f, 0.12f),
                new Vector2(0.94f, 0.88f),
                new Color(0.10f, 0.16f, 0.25f, 0.99f),
                roundedCard);

            MilestoneTwoSandboxSetup.CreateTmpLabel(
                "ProfileTitle", card.transform,
                new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.97f),
                "Player Profile & Cloud", 42f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, font);

            TMP_Text accountStatusLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "AccountStatusLabel", card.transform,
                new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.875f),
                "Local Explorer (Offline Save)", 24f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Color(0.76f, 0.90f, 1f, 1f), font);

            TMP_Text syncStatusLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "SyncStatusLabel", card.transform,
                new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.795f),
                "Pending Queue: 0 | Offline ready", 21f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.74f, 0.82f, 0.92f, 1f), font);

            TMP_InputField displayNameInput = CreateTmpInputField(
                "DisplayNameInput", card.transform,
                new Vector2(0.06f, 0.64f), new Vector2(0.68f, 0.72f),
                "Display Name...", roundedCard, font, TMP_InputField.ContentType.Standard);

            Button saveNameBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "SaveNameButton", card.transform,
                new Vector2(0.70f, 0.64f), new Vector2(0.94f, 0.72f),
                "Save", new Color(0.20f, 0.56f, 0.44f, 1f), roundedCard, font, 26f);

            TMP_InputField emailInput = CreateTmpInputField(
                "EmailInput", card.transform,
                new Vector2(0.06f, 0.53f), new Vector2(0.94f, 0.61f),
                "Email address (optional)", roundedCard, font, TMP_InputField.ContentType.EmailAddress);

            TMP_InputField passwordInput = CreateTmpInputField(
                "PasswordInput", card.transform,
                new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.50f),
                "Password (min 6 chars)", roundedCard, font, TMP_InputField.ContentType.Password);

            Button guestSignInBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "GuestSignInButton", card.transform,
                new Vector2(0.06f, 0.31f), new Vector2(0.94f, 0.39f),
                "Continue as Guest (Cloud Save)", new Color(0.22f, 0.48f, 0.76f, 1f), roundedCard, font, 26f);

            Button linkEmailBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "LinkEmailButton", card.transform,
                new Vector2(0.06f, 0.31f), new Vector2(0.94f, 0.39f),
                "Link Email & Password to Guest", new Color(0.76f, 0.54f, 0.16f, 1f), roundedCard, font, 25f);

            Button signInBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "SignInButton", card.transform,
                new Vector2(0.06f, 0.21f), new Vector2(0.49f, 0.29f),
                "Sign In", new Color(0.20f, 0.64f, 0.42f, 1f), roundedCard, font, 26f);

            Button signUpBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "SignUpButton", card.transform,
                new Vector2(0.51f, 0.21f), new Vector2(0.94f, 0.29f),
                "Create Account", new Color(0.28f, 0.44f, 0.72f, 1f), roundedCard, font, 25f);

            Button syncNowBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "SyncNowButton", card.transform,
                new Vector2(0.06f, 0.11f), new Vector2(0.62f, 0.19f),
                "Sync Cloud Now", new Color(0.18f, 0.52f, 0.68f, 1f), roundedCard, font, 26f);

            Button signOutBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "SignOutButton", card.transform,
                new Vector2(0.64f, 0.11f), new Vector2(0.94f, 0.19f),
                "Sign Out", new Color(0.68f, 0.26f, 0.26f, 1f), roundedCard, font, 24f);

            TMP_Text feedbackLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "FeedbackLabel", card.transform,
                new Vector2(0.06f, 0.06f), new Vector2(0.64f, 0.105f),
                string.Empty, 20f, FontStyles.Normal,
                TextAlignmentOptions.Left, new Color(0.98f, 0.84f, 0.42f, 1f), font);

            Button closeBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "CloseProfileButton", card.transform,
                new Vector2(0.66f, 0.025f), new Vector2(0.94f, 0.095f),
                "Close", new Color(0.26f, 0.34f, 0.45f, 1f), roundedCard, font, 28f);

            overlay.SetActive(false);

            var modalSo = new SerializedObject(modalView);
            modalSo.FindProperty("modalRoot").objectReferenceValue = overlay;
            modalSo.FindProperty("accountStatusLabel").objectReferenceValue = accountStatusLabel;
            modalSo.FindProperty("syncStatusLabel").objectReferenceValue = syncStatusLabel;
            modalSo.FindProperty("feedbackLabel").objectReferenceValue = feedbackLabel;
            modalSo.FindProperty("displayNameInput").objectReferenceValue = displayNameInput;
            modalSo.FindProperty("emailInput").objectReferenceValue = emailInput;
            modalSo.FindProperty("passwordInput").objectReferenceValue = passwordInput;
            modalSo.FindProperty("saveDisplayNameButton").objectReferenceValue = saveNameBtn;
            modalSo.FindProperty("guestSignInButton").objectReferenceValue = guestSignInBtn;
            modalSo.FindProperty("signInButton").objectReferenceValue = signInBtn;
            modalSo.FindProperty("signUpButton").objectReferenceValue = signUpBtn;
            modalSo.FindProperty("linkEmailButton").objectReferenceValue = linkEmailBtn;
            modalSo.FindProperty("syncNowButton").objectReferenceValue = syncNowBtn;
            modalSo.FindProperty("signOutButton").objectReferenceValue = signOutBtn;
            modalSo.FindProperty("closeButton").objectReferenceValue = closeBtn;
            modalSo.ApplyModifiedPropertiesWithoutUndo();

            return modalView;
        }

        private static TMP_InputField CreateTmpInputField(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            string placeholderText,
            Sprite roundedCard,
            TMP_FontAsset font,
            TMP_InputField.ContentType contentType)
        {
            GameObject root = MilestoneTwoSandboxSetup.CreateUiPanel(
                name, parent, anchorMin, anchorMax, new Color(0.06f, 0.10f, 0.17f, 1f), roundedCard);

            TMP_InputField input = root.AddComponent<TMP_InputField>();
            input.contentType = contentType;
            input.characterLimit = 128;

            var textArea = new GameObject("TextArea");
            textArea.transform.SetParent(root.transform, false);
            RectTransform areaRect = textArea.AddComponent<RectTransform>();
            areaRect.anchorMin = Vector2.zero;
            areaRect.anchorMax = Vector2.one;
            areaRect.offsetMin = new Vector2(18f, 6f);
            areaRect.offsetMax = new Vector2(-18f, -6f);
            textArea.AddComponent<RectMask2D>();

            TMP_Text placeholder = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "Placeholder", textArea.transform,
                Vector2.zero, Vector2.one,
                placeholderText, 24f, FontStyles.Italic,
                TextAlignmentOptions.MidlineLeft, new Color(0.55f, 0.66f, 0.80f, 0.80f), font);

            TMP_Text textComponent = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "Text", textArea.transform,
                Vector2.zero, Vector2.one,
                string.Empty, 24f, FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft, Color.white, font);
            textComponent.richText = false;

            input.textViewport = areaRect;
            input.placeholder = placeholder;
            input.textComponent = textComponent;
            if (font != null)
            {
                input.fontAsset = font;
            }
            input.pointSize = 24f;
            return input;
        }
    }
}
