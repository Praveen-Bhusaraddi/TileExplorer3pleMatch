using System.IO;
using TileExplorer.Core;
using TileExplorer.Tiles;
using TileExplorer.Utilities;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TileExplorer.Editor
{
    /// <summary>
    /// Deterministically configures Milestone 1 project settings, URP mobile defaults,
    /// core config assets, the 3D tile prefab, Bootstrap scene, and TileTest scene.
    /// </summary>
    public static class MilestoneOneProjectSetup
    {
        public const string AppId = "com.tileexplorer.triplematch";
        public const string CompanyName = "TileExplorer";
        public const string ProductName = "Tile Explorer -- 3ple Match";

        public const string AppConfigPath = "Assets/Data/Config/AppConfig.asset";
        public const string TileBodyMeshPath = "Assets/Art/Models/BeveledTileBody.asset";
        public const string TileAccentMeshPath = "Assets/Art/Models/BeveledTileAccent.asset";
        public const string TilePrefabPath = "Assets/Prefabs/Tiles/Tile_Prototype.prefab";
        public const string BootstrapScenePath = "Assets/Scenes/Bootstrap.unity";
        public const string TileTestScenePath = "Assets/Scenes/TileTest.unity";
        public const string MobileRpAssetPath = "Assets/Settings/Mobile_RPAsset.asset";

        [MenuItem("TileExplorer/Milestone 1/Run Full Setup")]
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
            EnsureTextMeshProEssentialsImported();
            ConfigurePlayerAndQualitySettings();
            ConfigureMobileUrpAsset();

            AppConfig appConfig = EnsureAppConfigAsset();

            Mesh bodyMesh = EnsureMeshAsset(TileBodyMeshPath, "BeveledTileBody", new Vector3(0.96f, 0.30f, 1.16f), 0.055f);
            Mesh accentMesh = EnsureMeshAsset(TileAccentMeshPath, "BeveledTileAccent", new Vector3(0.80f, 0.06f, 0.98f), 0.020f);

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null)
            {
                litShader = Shader.Find("Standard");
            }

            Material bodyMat = EnsureMaterialAsset("Assets/Art/Materials/Mat_TileBody.mat", litShader, new Color(0.97f, 0.95f, 0.90f, 1f), 0.35f);
            Material accentMat = EnsureMaterialAsset("Assets/Art/Materials/Mat_TileAccent.mat", litShader, new Color(0.24f, 0.68f, 0.85f, 1f), 0.28f);
            Material boardMat = EnsureMaterialAsset("Assets/Art/Materials/Mat_BoardSurface.mat", litShader, new Color(0.16f, 0.25f, 0.34f, 1f), 0.15f);

            TMP_FontAsset defaultFont = FindDefaultTmpFont();
            GameObject tilePrefab = CreateOrUpdateTilePrefab(bodyMesh, accentMesh, bodyMat, accentMat, defaultFont);

            CreateBootstrapScene(appConfig);
            CreateTileTestScene(tilePrefab, boardMat, defaultFont);
            ConfigureBuildScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MilestoneOneProjectSetup] Milestone 1 setup completed cleanly.");
        }

        private static void EnsureTextMeshProEssentialsImported()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                return;
            }

            string tmpPackageFullPath = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            if (File.Exists(tmpPackageFullPath))
            {
                AssetDatabase.ImportPackage(tmpPackageFullPath, false);
                AssetDatabase.Refresh();
                Debug.Log("[MilestoneOneProjectSetup] Imported TMP Essential Resources.");
            }
            else
            {
                Debug.LogWarning($"[MilestoneOneProjectSetup] Could not find TMP Essential Resources at: {tmpPackageFullPath}");
            }
        }

        private static void ConfigurePlayerAndQualitySettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = "0.1.0";

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, AppId);

            // Portrait orientation lock for mobile puzzle experience
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Color space & Android/iOS production baseline
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.hideHomeButton = false;

            // Default Android & iOS quality level to Mobile (index 0)
            string[] qualityNames = QualitySettings.names;
            int mobileIndex = System.Array.IndexOf(qualityNames, "Mobile");
            if (mobileIndex >= 0)
            {
                QualitySettings.SetQualityLevel(mobileIndex, false);
            }
        }

        private static void ConfigureMobileUrpAsset()
        {
            UniversalRenderPipelineAsset mobileUrp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileRpAssetPath);
            if (mobileUrp == null)
            {
                Debug.LogWarning($"[MilestoneOneProjectSetup] Mobile URP asset not found at {MobileRpAssetPath}");
                return;
            }

            mobileUrp.renderScale = 1.0f;
            mobileUrp.msaaSampleCount = 2;
            mobileUrp.shadowDistance = 25f;
            mobileUrp.supportsHDR = false;
            mobileUrp.supportsCameraDepthTexture = false;
            mobileUrp.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(mobileUrp);
        }

        private static AppConfig EnsureAppConfigAsset()
        {
            EnsureFolder("Assets/Data/Config");
            AppConfig config = AssetDatabase.LoadAssetAtPath<AppConfig>(AppConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<AppConfig>();
                AssetDatabase.CreateAsset(config, AppConfigPath);
            }

            EditorUtility.SetDirty(config);
            return config;
        }

        private static Mesh EnsureMeshAsset(string path, string meshName, Vector3 size, float bevelRadius)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            Mesh mesh = MilestoneOneMeshGenerator.CreateBeveledBoxMesh(meshName, size, bevelRadius, 3);
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Material EnsureMaterialAsset(string path, Shader shader, Color baseColor, float smoothness)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", baseColor);
            }
            else
            {
                mat.color = baseColor;
            }

            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static TMP_FontAsset FindDefaultTmpFont()
        {
            string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
            if (guids.Length == 0)
            {
                guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            }

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (font != null)
                {
                    return font;
                }
            }

            if (TMP_Settings.instance != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            return null;
        }

        private static GameObject CreateOrUpdateTilePrefab(
            Mesh bodyMesh,
            Mesh accentMesh,
            Material bodyMat,
            Material accentMat,
            TMP_FontAsset font)
        {
            EnsureFolder("Assets/Prefabs/Tiles");

            GameObject root = new GameObject("Tile_Prototype");
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.16f, 0f);
            collider.size = new Vector3(0.96f, 0.34f, 1.16f);

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);

            GameObject bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(visualRoot.transform, false);
            bodyGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            bodyGo.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
            bodyGo.AddComponent<MeshRenderer>().sharedMaterial = bodyMat;

            GameObject accentGo = new GameObject("FaceAccent");
            accentGo.transform.SetParent(visualRoot.transform, false);
            accentGo.transform.localPosition = new Vector3(0f, 0.305f, 0f);
            accentGo.AddComponent<MeshFilter>().sharedMesh = accentMesh;
            MeshRenderer accentRenderer = accentGo.AddComponent<MeshRenderer>();
            accentRenderer.sharedMaterial = accentMat;

            GameObject labelGo = new GameObject("FaceLabel");
            labelGo.transform.SetParent(visualRoot.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0.342f, 0f);
            labelGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            RectTransform labelRect = labelGo.AddComponent<RectTransform>();
            labelRect.sizeDelta = new Vector2(0.75f, 0.90f);

            TextMeshPro tmp = labelGo.AddComponent<TextMeshPro>();
            if (font != null)
            {
                tmp.font = font;
            }
            tmp.text = "A";
            tmp.fontSize = 5.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            TileVisualPrototype prototype = root.AddComponent<TileVisualPrototype>();
            SerializedObject serializedTile = new SerializedObject(prototype);
            serializedTile.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
            serializedTile.FindProperty("accentRenderer").objectReferenceValue = accentRenderer;
            serializedTile.FindProperty("faceLabel").objectReferenceValue = tmp;
            serializedTile.ApplyModifiedPropertiesWithoutUndo();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, TilePrefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static void CreateBootstrapScene(AppConfig appConfig)
        {
            EnsureFolder("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            Camera cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.14f, 0.21f, 1f);
            cam.orthographic = true;
            cam.cullingMask = 0;
            UniversalAdditionalCameraData camData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            cameraGo.AddComponent<AudioListener>();

            GameObject bootstrapGo = new GameObject("GameBootstrap");
            GameBootstrap bootstrap = bootstrapGo.AddComponent<GameBootstrap>();
            SerializedObject serializedBootstrap = new SerializedObject(bootstrap);
            serializedBootstrap.FindProperty("appConfig").objectReferenceValue = appConfig;
            serializedBootstrap.FindProperty("loadInitialSceneOnStart").boolValue = true;
            serializedBootstrap.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, BootstrapScenePath);
        }

        private static void CreateTileTestScene(GameObject tilePrefab, Material boardMat, TMP_FontAsset font)
        {
            EnsureFolder("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Portrait Camera framing the 3x3 + stacked sample tiles cleanly in upper-middle viewport
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            Camera cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.19f, 0.29f, 1f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 50f;
            cameraGo.transform.position = new Vector3(0f, 6.2f, -3.5f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.15f, -0.15f));
            UniversalAdditionalCameraData camData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            cameraGo.AddComponent<AudioListener>();

            // Warm key light
            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.97f, 0.92f, 1f);
            light.intensity = 1.45f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
            lightGo.AddComponent<UniversalAdditionalLightData>();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.48f, 0.56f, 1f);

            // Stylized board plinth
            GameObject boardGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boardGo.name = "TestBoardSurface";
            boardGo.transform.position = new Vector3(0f, -0.15f, 0f);
            boardGo.transform.localScale = new Vector3(4.2f, 0.3f, 5.0f);
            boardGo.GetComponent<MeshRenderer>().sharedMaterial = boardMat;
            Object.DestroyImmediate(boardGo.GetComponent<BoxCollider>());

            // Sample layered 3D tiles (3x3 base + 3 elevated layer-1 tiles)
            GameObject tilesRoot = new GameObject("SampleTiles");
            string[] codes = { "A", "B", "C", "B", "C", "A", "C", "A", "B" };
            Color[] palette =
            {
                new Color(0.92f, 0.36f, 0.34f, 1f),
                new Color(0.24f, 0.68f, 0.85f, 1f),
                new Color(0.32f, 0.76f, 0.48f, 1f)
            };

            const float spacingX = 1.12f;
            const float spacingZ = 1.32f;
            int idx = 0;
            for (int row = -1; row <= 1; row++)
            {
                for (int col = -1; col <= 1; col++)
                {
                    GameObject tileGo = (GameObject)PrefabUtility.InstantiatePrefab(tilePrefab);
                    tileGo.name = $"Tile_L0_{idx:D2}";
                    tileGo.transform.SetParent(tilesRoot.transform, false);
                    tileGo.transform.position = new Vector3(col * spacingX, 0f, -row * spacingZ);

                    TileVisualPrototype visual = tileGo.GetComponent<TileVisualPrototype>();
                    visual.Configure(codes[idx], palette[idx % palette.Length]);
                    idx++;
                }
            }

            // Elevated layer-1 tiles demonstrating Z/Y stacking
            string[] topCodes = { "★", "★", "★" };
            Color goldColor = new Color(0.96f, 0.72f, 0.22f, 1f);
            for (int i = 0; i < 3; i++)
            {
                GameObject topTile = (GameObject)PrefabUtility.InstantiatePrefab(tilePrefab);
                topTile.name = $"Tile_L1_{i:D2}";
                topTile.transform.SetParent(tilesRoot.transform, false);
                topTile.transform.position = new Vector3((i - 1) * 0.56f, 0.32f, 0f);
                topTile.GetComponent<TileVisualPrototype>().Configure(topCodes[i], goldColor);
            }

            // Portrait Responsive SafeArea HUD
            TMP_Text statusText = CreatePortraitHudCanvas(font);

            // Tap Input controller
            GameObject inputGo = new GameObject("PrototypeTileTapInput");
            PrototypeTileTapInput tapInput = inputGo.AddComponent<PrototypeTileTapInput>();
            SerializedObject serializedInput = new SerializedObject(tapInput);
            serializedInput.FindProperty("targetCamera").objectReferenceValue = cam;
            serializedInput.FindProperty("statusLabel").objectReferenceValue = statusText;
            serializedInput.ApplyModifiedPropertiesWithoutUndo();

            // EventSystem using New Input System
            GameObject eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = eventSystemGo.AddComponent<InputSystemUIInputModule>();
            uiModule.AssignDefaultActions();

            EditorSceneManager.SaveScene(scene, TileTestScenePath);
        }

        private static TMP_Text CreatePortraitHudCanvas(TMP_FontAsset font)
        {
            GameObject canvasGo = new GameObject("Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject safeAreaGo = new GameObject("SafeAreaRoot");
            safeAreaGo.transform.SetParent(canvasGo.transform, false);
            RectTransform safeRect = safeAreaGo.AddComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeAreaGo.AddComponent<SafeAreaFitter>();

            // Top title label
            GameObject titleGo = new GameObject("HeaderTitle");
            titleGo.transform.SetParent(safeAreaGo.transform, false);
            RectTransform titleRect = titleGo.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.05f, 0.88f);
            titleRect.anchorMax = new Vector2(0.95f, 0.96f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            TextMeshProUGUI titleText = titleGo.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                titleText.font = font;
            }
            titleText.text = "Tile Explorer -- 3ple Match\n<size=65%>Milestone 1: URP 3D Tile & Touch Test</size>";
            titleText.fontSize = 48f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Color.white;

            // Bottom tap feedback bar
            GameObject statusGo = new GameObject("TapStatusLabel");
            statusGo.transform.SetParent(safeAreaGo.transform, false);
            RectTransform statusRect = statusGo.AddComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.06f, 0.05f);
            statusRect.anchorMax = new Vector2(0.94f, 0.13f);
            statusRect.offsetMin = Vector2.zero;
            statusRect.offsetMax = Vector2.zero;

            TextMeshProUGUI statusText = statusGo.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                statusText.font = font;
            }
            statusText.text = "Tap any 3D tile to test Input System + bounce";
            statusText.fontSize = 34f;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.color = new Color(0.93f, 0.96f, 1f, 1f);

            return statusText;
        }

        private static void ConfigureBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootstrapScenePath, true),
                new EditorBuildSettingsScene(TileTestScenePath, true)
            };
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (string.IsNullOrEmpty(assetFolderPath))
            {
                return;
            }

            string normalized = assetFolderPath.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(normalized))
            {
                return;
            }

            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
