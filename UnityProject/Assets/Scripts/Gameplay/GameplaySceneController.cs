using System.Collections;
using System.Collections.Generic;
using TileExplorer.Audio;
using TileExplorer.Backend;
using TileExplorer.Board;
using TileExplorer.Boosters;
using TileExplorer.Core;
using TileExplorer.Economy;
using TileExplorer.Levels;
using TileExplorer.Matching;
using TileExplorer.Monetization;
using TileExplorer.Persistence;
using TileExplorer.Tiles;
using TileExplorer.UI;
using TileExplorer.Utilities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TileExplorer.Gameplay
{
    /// <summary>
    /// Connects the pure C# GameSessionController to pooled 3D TileViews, TrayView, Input System, and SafeArea HUD.
    /// </summary>
    public sealed class GameplaySceneController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField]
        private Camera mainCamera;

        [SerializeField]
        private Transform boardOriginTransform;

        [SerializeField]
        private TrayView trayView;

        [SerializeField]
        private GameplayHudView hudView;

        [SerializeField]
        private GameplayBackdropController backdropController;

        [SerializeField]
        private MatchVfxService matchVfxService;

        [SerializeField]
        private ShopModalView gameplayShopModal;

        [Header("Assets & Pooling")]
        [SerializeField]
        private GameObject tilePrefab;

        [SerializeField]
        private TileCatalogSO tileCatalog;

        [SerializeField]
        private LevelCatalogSO levelCatalog;

        [SerializeField]
        private AudioCueCatalogSO audioCatalog;

        [SerializeField]
        private LayerMask tileLayerMask = ~0;

        [Header("Animation Timings")]
        [SerializeField, Min(0.05f)]
        private float flyToTrayDuration = 0.22f;

        [SerializeField, Min(0.05f)]
        private float matchPopDuration = 0.20f;

        [SerializeField, Min(0.05f)]
        private float undoReturnDuration = 0.22f;

        private readonly RaycastHit[] raycastBuffer = new RaycastHit[1];
        private readonly Dictionary<int, TileView> boardViewsById = new Dictionary<int, TileView>(32);
        private readonly List<BoardTileState> activeBoardBuffer = new List<BoardTileState>(32);

        private ComponentPool<TileView> tilePool;
        private Transform poolContainer;
        private GameSessionController session;
        private InputAction pointerPressAction;
        private InputAction pointerPositionAction;

        private bool hammerTargetingActive;
        private int activeHintTileId = -1;
        private int animationGeneration;
        private bool isPaused;
        private bool outcomeRecordedForRun;
        private bool awaitingAdTransition;
        private Vector3 initialBoardOriginPosition;
        private bool initialBoardOriginCaptured;

        public GameSessionController Session => session;
        public int ActiveLevelNumber { get; private set; }
        public int ActiveLevelTileCount { get; private set; }
        public LevelDefinitionSO ActiveLevelDefinition { get; private set; }
        public bool IsPaused => isPaused;

        private void Awake()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (RuntimeServices.Audio is NullAudioService)
            {
                SoundService.EnsureInstance(audioCatalog, LevelSessionBridge.Progress.AudioEnabled);
            }

            if (RuntimeServices.Haptics is NullHapticsService)
            {
                RuntimeServices.Haptics = new MobileHapticsService(LevelSessionBridge.Progress.HapticsEnabled);
            }

            var poolRootGo = new GameObject("TilePool");
            poolRootGo.transform.SetParent(transform, false);
            poolContainer = poolRootGo.transform;

            TileView tileViewPrefab = tilePrefab != null ? tilePrefab.GetComponent<TileView>() : null;
            if (tileViewPrefab != null)
            {
                tilePool = new ComponentPool<TileView>(
                    tileViewPrefab,
                    poolContainer,
                    prewarmCount: 45,
                    onRelease: v => v.ResetForPool());
            }

            if (trayView != null)
            {
                trayView.ConfigureDefaultAnchorsIfMissing();
            }

            pointerPressAction = new InputAction("GameplayTapPress", InputActionType.Button, "<Pointer>/press");
            pointerPositionAction = new InputAction("GameplayTapPos", InputActionType.Value, "<Pointer>/position");

            SubscribeHud();
        }

        private void Start()
        {
            if (CloudRuntimeCoordinator.Current != null)
            {
                CloudRuntimeCoordinator.Current.EnsureInitialized();
            }
            else if (!LevelSessionBridge.HasProgressInstance)
            {
                LevelSessionBridge.Progress = new LocalSaveService();
            }

            if (MonetizationCoordinator.Current != null)
            {
                MonetizationCoordinator.Current.EnsureInitialized();
                if (TestAdOverlayView.Current != null)
                {
                    MonetizationCoordinator.Current.SetAdPresenter(TestAdOverlayView.Current);
                }

                // Display banner ad cleanly below the booster bar without overlapping board tiles
                MonetizationCoordinator.Current.RefreshBannerForScreen(true);
            }

            if (session != null)
            {
                return;
            }

            LevelCatalogSO catalog = levelCatalog != null ? levelCatalog : LevelSessionBridge.ActiveCatalog;
            if (catalog != null && catalog.TotalLevels > 0)
            {
                int targetLevel = LevelSessionBridge.SelectedLevelNumber > 0
                    ? LevelSessionBridge.SelectedLevelNumber
                    : Mathf.Clamp(LevelSessionBridge.Progress.HighestUnlockedLevel, 1, catalog.TotalLevels);

                LevelDefinitionSO levelDef = catalog.GetOrDefault(targetLevel);
                if (levelDef != null)
                {
                    StartCuratedLevel(levelDef);
                    return;
                }
            }

            StartSandboxLevel();
        }

        private void OnEnable()
        {
            pointerPressAction?.Enable();
            pointerPositionAction?.Enable();
            LevelSessionBridge.ProgressChanged += HandleExternalProgressChanged;
        }

        private void OnDisable()
        {
            pointerPressAction?.Disable();
            pointerPositionAction?.Disable();
            LevelSessionBridge.ProgressChanged -= HandleExternalProgressChanged;
        }

        private void Update()
        {
            if (pointerPressAction != null && pointerPressAction.WasPressedThisFrame())
            {
                HandlePointerPressed();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeHud();
            pointerPressAction?.Dispose();
            pointerPositionAction?.Dispose();
        }

        public void StartCuratedLevel(LevelDefinitionSO levelDef)
        {
            if (levelDef == null)
            {
                StartSandboxLevel();
                return;
            }

            ActiveLevelDefinition = levelDef;
            ActiveLevelNumber = levelDef.LevelNumber;
            LevelSessionBridge.SelectedLevelNumber = levelDef.LevelNumber;

            IReadOnlyList<TilePlacement> placements = levelDef.ToTilePlacements();
            BeginBoardSession(placements);
        }

        public void StartSandboxLevel(IReadOnlyList<TilePlacement> customPlacements = null)
        {
            ActiveLevelDefinition = null;
            ActiveLevelNumber = 0;

            IReadOnlyList<TilePlacement> placements = customPlacements ?? GameplaySandboxLevelProvider.CreateDefaultSandboxPlacements();
            BeginBoardSession(placements);
        }

        private void BeginBoardSession(IReadOnlyList<TilePlacement> placements)
        {
            animationGeneration++;
            StopAllCoroutines();
            ClearAllActiveViews();
            SetHammerTargetingMode(false);
            activeHintTileId = -1;
            isPaused = false;
            outcomeRecordedForRun = false;
            ActiveLevelTileCount = placements != null ? placements.Count : 0;

            if (hudView != null)
            {
                hudView.HidePause();
                hudView.HideOutcome();
                hudView.ShowStatusToast(string.Empty);
                hudView.SetHardLevelBannerVisible(ActiveLevelNumber > 0 && CuratedLevelPackBuilder.IsHardLevel(ActiveLevelNumber));
            }

            FrameBoardOriginForPlacements(placements);
            var board = new BoardModel(placements);
            session = new GameSessionController(board, randomProvider: new SeededRandomProvider());
            session.OutcomeReached += HandleOutcomeReached;
            RuntimeServices.StateController.TryTransitionTo(GameState.Playing);
            RuntimeServices.Analytics?.TrackEvent(AnalyticsEventNames.LevelStart, new Dictionary<string, string>
            {
                { "level", ActiveLevelNumber.ToString() },
                { "tile_count", ActiveLevelTileCount.ToString() }
            });

            SpawnBoardViews();
            backdropController?.ApplyChapterForLevel(ActiveLevelNumber);
            RefreshBoardAccessibilityAndHud();
        }

        private void FrameBoardOriginForPlacements(IReadOnlyList<TilePlacement> placements)
        {
            if (boardOriginTransform == null)
            {
                return;
            }

            if (!initialBoardOriginCaptured)
            {
                initialBoardOriginPosition = boardOriginTransform.position;
                initialBoardOriginCaptured = true;
            }

            Camera cam = mainCamera != null ? mainCamera : Camera.main;
            FitBoardOriginToViewport(
                boardOriginTransform,
                initialBoardOriginPosition,
                placements,
                cam,
                CuratedLevelPackBuilder.IsHardLevel(ActiveLevelNumber));
        }

        /// <summary>
        /// Scales and centers the 3D tile board using camera viewport projection so no border tile
        /// clips outside screen edges or collides with the Tray / Booster bars on any aspect ratio.
        /// </summary>
        public static void FitBoardOriginToViewport(
            Transform boardOrigin,
            Vector3 baseOriginPos,
            IReadOnlyList<TilePlacement> placements,
            Camera cam,
            bool isHardLevel)
        {
            if (boardOrigin == null)
            {
                return;
            }

            if (placements == null || placements.Count == 0)
            {
                boardOrigin.position = baseOriginPos;
                boardOrigin.localScale = Vector3.one;
                return;
            }

            if (cam == null)
            {
                boardOrigin.position = baseOriginPos;
                boardOrigin.localScale = Vector3.one;
                return;
            }

            PortraitCameraFitter fitter = cam.GetComponent<PortraitCameraFitter>();
            if (fitter != null)
            {
                fitter.ApplyFov();
            }

            float targetMinVy = 0.205f;
            float targetMaxVy = isHardLevel ? 0.680f : 0.750f;
            float maxSpanVx = 0.920f;
            float maxSpanVy = targetMaxVy - targetMinVy;
            float targetMidVy = (targetMinVy + targetMaxVy) * 0.5f;

            float scale = 1.0f;
            Vector3 pos = baseOriginPos;
            var boardPlane = new Plane(Vector3.up, baseOriginPos);

            for (int iter = 0; iter < 4; iter++)
            {
                boardOrigin.localScale = Vector3.one * scale;
                boardOrigin.position = pos;

                ComputeBoardViewportBounds(
                    boardOrigin,
                    placements,
                    cam,
                    out float minVx,
                    out float maxVx,
                    out float minVy,
                    out float maxVy);

                float curW = Mathf.Max(0.01f, maxVx - minVx);
                float curH = Mathf.Max(0.01f, maxVy - minVy);
                float desiredRatio = Mathf.Min(maxSpanVx / curW, maxSpanVy / curH);
                float nextScale = Mathf.Clamp(scale * desiredRatio, 0.48f, 1.0f);

                if (Mathf.Abs(nextScale - scale) > 0.002f)
                {
                    scale = nextScale;
                    boardOrigin.localScale = Vector3.one * scale;
                    ComputeBoardViewportBounds(
                        boardOrigin,
                        placements,
                        cam,
                        out minVx,
                        out maxVx,
                        out minVy,
                        out maxVy);
                }

                float curMidVx = (minVx + maxVx) * 0.5f;
                float curMidVy = (minVy + maxVy) * 0.5f;
                Ray curRay = cam.ViewportPointToRay(new Vector3(curMidVx, curMidVy, 0f));
                Ray targetRay = cam.ViewportPointToRay(new Vector3(0.50f, targetMidVy, 0f));
                if (boardPlane.Raycast(curRay, out float curEnter) && boardPlane.Raycast(targetRay, out float targetEnter))
                {
                    Vector3 delta = targetRay.GetPoint(targetEnter) - curRay.GetPoint(curEnter);
                    pos = new Vector3(pos.x + delta.x, baseOriginPos.y, pos.z + delta.z);
                }
            }

            boardOrigin.localScale = Vector3.one * scale;
            boardOrigin.position = pos;
        }

        private static void ComputeBoardViewportBounds(
            Transform boardOrigin,
            IReadOnlyList<TilePlacement> placements,
            Camera cam,
            out float minVx,
            out float maxVx,
            out float minVy,
            out float maxVy)
        {
            minVx = float.MaxValue;
            maxVx = float.MinValue;
            minVy = float.MaxValue;
            maxVy = float.MinValue;

            for (int i = 0; i < placements.Count; i++)
            {
                TilePlacement p = placements[i];
                Vector3 lp = BoardCoordinateMapper.ToWorldPosition(p.Layer, p.GridX, p.GridY, Vector3.zero);
                for (int corner = 0; corner < 8; corner++)
                {
                    float ox = (corner & 1) == 0 ? -0.52f : 0.52f;
                    float oz = (corner & 2) == 0 ? -0.62f : 0.62f;
                    float oy = (corner & 4) == 0 ? 0f : 0.32f;
                    Vector3 wp = boardOrigin.TransformPoint(new Vector3(lp.x + ox, lp.y + oy, lp.z + oz));
                    Vector3 vp = cam.WorldToViewportPoint(wp);
                    if (vp.x < minVx) minVx = vp.x;
                    if (vp.x > maxVx) maxVx = vp.x;
                    if (vp.y < minVy) minVy = vp.y;
                    if (vp.y > maxVy) maxVy = vp.y;
                }
            }
        }

        private void SubscribeHud()
        {
            if (hudView == null)
            {
                return;
            }

            hudView.HintClicked += HandleHintClicked;
            hudView.UndoClicked += HandleUndoClicked;
            hudView.ShuffleClicked += HandleShuffleClicked;
            hudView.HammerClicked += HandleHammerClicked;
            hudView.RestartClicked += HandleRestartClicked;
            hudView.PauseClicked += HandlePauseClicked;
            hudView.ResumeClicked += HandleResumeClicked;
            hudView.NextLevelClicked += HandleNextLevelClicked;
            hudView.LevelMapClicked += HandleLevelMapClicked;
            hudView.ShopClicked += HandleShopClicked;
            hudView.SoundToggleClicked += HandleSoundToggleClicked;
            hudView.HapticsToggleClicked += HandleHapticsToggleClicked;
            hudView.RewardedBonusCoinsClicked += HandleRewardedBonusCoinsClicked;
            hudView.RewardedContinueClicked += HandleRewardedContinueClicked;
            hudView.CoinContinueClicked += HandleCoinContinueClicked;
            if (gameplayShopModal != null) gameplayShopModal.ShopUpdated += HandleShopUpdated;
        }

        private void UnsubscribeHud()
        {
            if (hudView == null)
            {
                return;
            }

            hudView.HintClicked -= HandleHintClicked;
            hudView.UndoClicked -= HandleUndoClicked;
            hudView.ShuffleClicked -= HandleShuffleClicked;
            hudView.HammerClicked -= HandleHammerClicked;
            hudView.RestartClicked -= HandleRestartClicked;
            hudView.PauseClicked -= HandlePauseClicked;
            hudView.ResumeClicked -= HandleResumeClicked;
            hudView.NextLevelClicked -= HandleNextLevelClicked;
            hudView.LevelMapClicked -= HandleLevelMapClicked;
            hudView.ShopClicked -= HandleShopClicked;
            hudView.SoundToggleClicked -= HandleSoundToggleClicked;
            hudView.HapticsToggleClicked -= HandleHapticsToggleClicked;
            hudView.RewardedBonusCoinsClicked -= HandleRewardedBonusCoinsClicked;
            hudView.RewardedContinueClicked -= HandleRewardedContinueClicked;
            hudView.CoinContinueClicked -= HandleCoinContinueClicked;
            if (gameplayShopModal != null) gameplayShopModal.ShopUpdated -= HandleShopUpdated;
        }

        private void SpawnBoardViews()
        {
            if (tilePool == null)
            {
                Debug.LogError("[GameplaySceneController] Cannot spawn board tiles because tilePrefab is missing.");
                return;
            }

            bool colorFriendly = IsColorFriendlyActive();
            IReadOnlyList<BoardTileState> allTiles = session.Board.AllTiles;

            for (int i = 0; i < allTiles.Count; i++)
            {
                BoardTileState state = allTiles[i];
                if (!state.IsOnBoard)
                {
                    continue;
                }

                TileView view = tilePool.Get(boardOriginTransform);
                TileDefinitionSO def = tileCatalog != null ? tileCatalog.GetOrDefault(state.TypeId.Value) : null;
                view.Bind(state.InstanceId, def);
                view.SetColorFriendlyMode(colorFriendly);
                view.transform.localPosition = BoardCoordinateMapper.ToWorldPosition(state, Vector3.zero);
                view.transform.localRotation = Quaternion.identity;
                view.transform.localScale = Vector3.one;
                boardViewsById[state.InstanceId] = view;
            }
        }

        private void HandlePointerPressed()
        {
            if (isPaused || (gameplayShopModal != null && gameplayShopModal.IsOpen) || session == null || session.IsGameOver || session.InputLock.IsLocked || mainCamera == null || pointerPositionAction == null)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Vector2 screenPos = pointerPositionAction.ReadValue<Vector2>();
            Ray ray = mainCamera.ScreenPointToRay(screenPos);
            int hits = Physics.RaycastNonAlloc(ray, raycastBuffer, 100f, tileLayerMask, QueryTriggerInteraction.Ignore);
            if (hits == 0)
            {
                return;
            }

            TileView tappedView = raycastBuffer[0].collider.GetComponentInParent<TileView>();
            if (tappedView == null || !boardViewsById.ContainsKey(tappedView.InstanceId))
            {
                return;
            }

            if (hammerTargetingActive)
            {
                ExecuteHammerOnTile(tappedView.InstanceId);
                return;
            }

            SelectBoardTile(tappedView.InstanceId);
        }

        private void SelectBoardTile(int instanceId)
        {
            TileSelectResult result = session.TrySelectTile(instanceId);
            if (!result.Accepted)
            {
                RuntimeServices.Audio.PlaySfx(AudioCueId.TileBlocked);
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.TileSelect);
            RuntimeServices.Haptics.Trigger(HapticStrength.Light);
            ClearHintHighlight();
            StartCoroutine(AnimateTileSelectionSequence(result, animationGeneration));
        }

        private IEnumerator AnimateTileSelectionSequence(TileSelectResult result, int expectedGeneration)
        {
            using (session.InputLock.Acquire())
            {
                RefreshHudInteractability();

                if (boardViewsById.TryGetValue(result.SelectedInstanceId, out TileView selectedView))
                {
                    boardViewsById.Remove(result.SelectedInstanceId);
                    selectedView.SetInTrayState();
                    if (trayView != null)
                    {
                        selectedView.transform.SetParent(trayView.transform, true);
                    }
                    trayView.RegisterTileView(selectedView);

                    Vector3 flyTarget = trayView.GetSlotWorldPosition(result.TrayInsertIndex);
                    bool flyFinished = false;
                    selectedView.AnimateMoveTo(
                        flyTarget,
                        trayView.transform.rotation,
                        trayView.TrayTileScale,
                        flyToTrayDuration,
                        arcHeight: 0.42f,
                        onComplete: () => flyFinished = true);

                    if (!result.MatchResult.HasMatch)
                    {
                        trayView.SyncAllSlotPositions(session.Tray.Entries, flyToTrayDuration * 0.75f, result.SelectedInstanceId);
                    }

                    RefreshBoardAccessibilityAndHud();

                    while (!flyFinished)
                    {
                        if (expectedGeneration != animationGeneration) yield break;
                        yield return null;
                    }
                }
                else
                {
                    RefreshBoardAccessibilityAndHud();
                }

                if (result.MatchResult.HasMatch)
                {
                    yield return AnimateMatchedTriple(result.MatchResult, expectedGeneration);
                    if (expectedGeneration != animationGeneration) yield break;
                    trayView.SyncAllSlotPositions(session.Tray.Entries, 0.14f);
                    yield return new WaitForSeconds(0.14f);
                }
            }

            if (expectedGeneration == animationGeneration)
            {
                RefreshBoardAccessibilityAndHud();
                PresentOutcomeIfGameOver();
            }
        }

        private IEnumerator AnimateMatchedTriple(MatchResolutionResult match, int expectedGeneration)
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.TripleMatch);
            RuntimeServices.Haptics.Trigger(HapticStrength.Medium);
            int[] ids = { match.FirstInstanceId, match.SecondInstanceId, match.ThirdInstanceId };
            int pendingPops = 0;
            Vector3 burstAccum = Vector3.zero;
            int burstSamples = 0;

            for (int i = 0; i < ids.Length; i++)
            {
                if (!trayView.TryTakeTileView(ids[i], out TileView matchedView) || matchedView == null)
                {
                    continue;
                }

                burstAccum += matchedView.transform.position;
                burstSamples++;
                pendingPops++;
                TileView captured = matchedView;
                captured.PlayMatchPop(matchPopDuration, () =>
                {
                    pendingPops--;
                    tilePool?.Release(captured);
                });
            }

            if (burstSamples > 0)
            {
                matchVfxService?.PlayMatchBurst(burstAccum / burstSamples);
            }

            while (pendingPops > 0)
            {
                if (expectedGeneration != animationGeneration) yield break;
                yield return null;
            }
        }

        private void HandleHintClicked()
        {
            if (isPaused || (gameplayShopModal != null && gameplayShopModal.IsOpen) || session == null || session.IsGameOver || session.InputLock.IsLocked)
            {
                return;
            }

            SetHammerTargetingMode(false);
            HintResult hint = session.TryUseHint();
            if (!hint.Success)
            {
                hudView?.ShowStatusToast("No valid hint move available.");
                return;
            }

            if (!TryConsumeOrPurchaseBooster(BoosterType.Hint, out bool spentCoins, out int coinCost))
            {
                return;
            }

            hudView?.ShowStatusToast(spentCoins ? $"Used Hint (-{coinCost} Coins)" : string.Empty);
            RuntimeServices.Audio.PlaySfx(AudioCueId.BoosterUse);
            RuntimeServices.Haptics.Trigger(HapticStrength.Light);
            TrackBoosterUsedAnalytics("hint");
            ClearHintHighlight();
            activeHintTileId = hint.SuggestedInstanceId;
            if (boardViewsById.TryGetValue(activeHintTileId, out TileView hintView))
            {
                hintView.SetHintHighlight(true);
            }
            RefreshBoosterBadgesAndCoins();
        }

        private void HandleUndoClicked()
        {
            if (isPaused || (gameplayShopModal != null && gameplayShopModal.IsOpen) || session == null || session.IsGameOver || session.InputLock.IsLocked)
            {
                return;
            }

            SetHammerTargetingMode(false);
            ClearHintHighlight();

            if (!session.CanUndo)
            {
                return;
            }

            if (!TryConsumeOrPurchaseBooster(BoosterType.Undo, out bool spentCoins, out int coinCost))
            {
                return;
            }

            UndoResult undo = session.TryUseUndo();
            if (!undo.Success)
            {
                return;
            }

            hudView?.ShowStatusToast(spentCoins ? $"Undo (-{coinCost} Coins)" : string.Empty);
            RuntimeServices.Audio.PlaySfx(AudioCueId.BoosterUse);
            RuntimeServices.Haptics.Trigger(HapticStrength.Light);
            TrackBoosterUsedAnalytics("undo");
            RefreshBoosterBadgesAndCoins();
            StartCoroutine(AnimateUndoSequence(undo, animationGeneration));
        }

        private IEnumerator AnimateUndoSequence(UndoResult undo, int expectedGeneration)
        {
            using (session.InputLock.Acquire())
            {
                RefreshHudInteractability();

                if (trayView.TryTakeTileView(undo.RestoredInstanceId, out TileView restoredView)
                    && session.Board.TryGetTile(undo.RestoredInstanceId, out BoardTileState tileState))
                {
                    Vector3 boardPos = boardOriginTransform != null
                        ? boardOriginTransform.TransformPoint(BoardCoordinateMapper.ToWorldPosition(tileState, Vector3.zero))
                        : BoardCoordinateMapper.ToWorldPosition(tileState, Vector3.zero);
                    Vector3 boardScale = boardOriginTransform != null ? boardOriginTransform.localScale : Vector3.one;
                    boardViewsById[undo.RestoredInstanceId] = restoredView;

                    bool finished = false;
                    restoredView.AnimateMoveTo(
                        boardPos,
                        Quaternion.identity,
                        boardScale,
                        undoReturnDuration,
                        arcHeight: 0.38f,
                        onComplete: () =>
                        {
                            if (boardOriginTransform != null)
                            {
                                restoredView.transform.SetParent(boardOriginTransform, true);
                                restoredView.transform.localScale = Vector3.one;
                            }
                            finished = true;
                        });

                    trayView.SyncAllSlotPositions(session.Tray.Entries, 0.16f);
                    RefreshBoardAccessibilityAndHud();

                    while (!finished)
                    {
                        if (expectedGeneration != animationGeneration) yield break;
                        yield return null;
                    }
                }
            }

            if (expectedGeneration == animationGeneration)
            {
                RefreshBoardAccessibilityAndHud();
            }
        }

        private void HandleShuffleClicked()
        {
            if (isPaused || (gameplayShopModal != null && gameplayShopModal.IsOpen) || session == null || session.IsGameOver || session.InputLock.IsLocked)
            {
                return;
            }

            SetHammerTargetingMode(false);
            ClearHintHighlight();

            if (session.Board.RemainingCount < 2)
            {
                return;
            }

            if (!TryConsumeOrPurchaseBooster(BoosterType.Shuffle, out bool spentCoins, out int coinCost))
            {
                return;
            }

            ShuffleResult result = session.TryUseShuffle();
            if (!result.Success)
            {
                return;
            }

            hudView?.ShowStatusToast(spentCoins ? $"Shuffled (-{coinCost} Coins)" : string.Empty);
            RuntimeServices.Audio.PlaySfx(AudioCueId.BoosterUse);
            RuntimeServices.Haptics.Trigger(HapticStrength.Medium);
            TrackBoosterUsedAnalytics("shuffle");
            RefreshBoosterBadgesAndCoins();
            StartCoroutine(AnimateShuffleSequence(animationGeneration));
        }

        private IEnumerator AnimateShuffleSequence(int expectedGeneration)
        {
            using (session.InputLock.Acquire())
            {
                RefreshHudInteractability();
                session.Board.GetActiveTiles(activeBoardBuffer);

                int pending = 0;
                for (int i = 0; i < activeBoardBuffer.Count; i++)
                {
                    BoardTileState state = activeBoardBuffer[i];
                    if (!boardViewsById.TryGetValue(state.InstanceId, out TileView view))
                    {
                        continue;
                    }

                    TileDefinitionSO def = tileCatalog != null ? tileCatalog.GetOrDefault(state.TypeId.Value) : null;
                    view.ApplyDefinition(def);
                    pending++;
                    view.PlayShuffleAnimation(0.28f, () => pending--);
                }

                while (pending > 0)
                {
                    if (expectedGeneration != animationGeneration) yield break;
                    yield return null;
                }
            }

            if (expectedGeneration == animationGeneration)
            {
                RefreshBoardAccessibilityAndHud();
            }
        }

        private void HandleHammerClicked()
        {
            if (isPaused || session == null || session.IsGameOver || session.InputLock.IsLocked)
            {
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            ClearHintHighlight();
            SetHammerTargetingMode(!hammerTargetingActive);
        }

        private void ExecuteHammerOnTile(int targetBoardInstanceId)
        {
            HammerResult hammer = session.TryUseHammer(targetBoardInstanceId);
            SetHammerTargetingMode(false);
            if (!hammer.Success)
            {
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.BoosterUse);
            RuntimeServices.Haptics.Trigger(HapticStrength.Medium);
            TrackBoosterUsedAnalytics("hammer");
            StartCoroutine(AnimateHammerSequence(hammer, animationGeneration));
        }

        private IEnumerator AnimateHammerSequence(HammerResult hammer, int expectedGeneration)
        {
            using (session.InputLock.Acquire())
            {
                RefreshHudInteractability();
                int pending = 0;

                for (int i = 0; i < hammer.RemovedFromBoardIds.Count; i++)
                {
                    int id = hammer.RemovedFromBoardIds[i];
                    if (!boardViewsById.TryGetValue(id, out TileView view))
                    {
                        continue;
                    }

                    boardViewsById.Remove(id);
                    matchVfxService?.PlayMatchBurst(view.transform.position);
                    pending++;
                    TileView captured = view;
                    captured.PlayMatchPop(matchPopDuration, () =>
                    {
                        pending--;
                        tilePool?.Release(captured);
                    });
                }

                for (int i = 0; i < hammer.RemovedFromTrayIds.Count; i++)
                {
                    int id = hammer.RemovedFromTrayIds[i];
                    if (!trayView.TryTakeTileView(id, out TileView view))
                    {
                        continue;
                    }

                    pending++;
                    TileView captured = view;
                    captured.PlayMatchPop(matchPopDuration, () =>
                    {
                        pending--;
                        tilePool?.Release(captured);
                    });
                }

                while (pending > 0)
                {
                    if (expectedGeneration != animationGeneration) yield break;
                    yield return null;
                }

                trayView.SyncAllSlotPositions(session.Tray.Entries, 0.14f);
                RefreshBoardAccessibilityAndHud();
            }

            if (expectedGeneration == animationGeneration)
            {
                RefreshBoardAccessibilityAndHud();
                PresentOutcomeIfGameOver();
            }
        }

        private void HandleRestartClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (ActiveLevelDefinition != null)
            {
                StartCuratedLevel(ActiveLevelDefinition);
            }
            else
            {
                StartSandboxLevel();
            }
        }

        private void HandlePauseClicked()
        {
            if (session == null || session.IsGameOver)
            {
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            isPaused = true;
            SetHammerTargetingMode(false);
            RuntimeServices.StateController.TryTransitionTo(GameState.Paused);
            RefreshHudInteractability();
            if (hudView != null)
            {
                ILevelProgressService progress = LevelSessionBridge.Progress;
                hudView.ShowPause(ResolveHeaderTitle(), progress.AudioEnabled, progress.HapticsEnabled);
            }
        }

        private void HandleResumeClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            isPaused = false;
            RuntimeServices.StateController.TryTransitionTo(GameState.Playing);
            if (hudView != null)
            {
                hudView.HidePause();
            }

            RefreshHudInteractability();
        }

        private async void HandleNextLevelClicked()
        {
            if (awaitingAdTransition) return;
            awaitingAdTransition = true;

            try
            {
                RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
                await TryShowNaturalBreakInterstitialAsync();

                LevelCatalogSO catalog = levelCatalog != null ? levelCatalog : LevelSessionBridge.ActiveCatalog;
                if (catalog != null && ActiveLevelNumber > 0 && catalog.TryGetLevel(ActiveLevelNumber + 1, out LevelDefinitionSO nextLevel))
                {
                    StartCuratedLevel(nextLevel);
                }
                else
                {
                    RuntimeServices.StateController.TryTransitionTo(GameState.LevelMap);
                    SceneManager.LoadScene("LevelMap", LoadSceneMode.Single);
                }
            }
            finally
            {
                awaitingAdTransition = false;
            }
        }

        private async void HandleLevelMapClicked()
        {
            if (awaitingAdTransition) return;
            awaitingAdTransition = true;

            try
            {
                RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
                await TryShowNaturalBreakInterstitialAsync();
                RuntimeServices.StateController.TryTransitionTo(GameState.LevelMap);
                SceneManager.LoadScene("LevelMap", LoadSceneMode.Single);
            }
            finally
            {
                awaitingAdTransition = false;
            }
        }

        private async System.Threading.Tasks.Task TryShowNaturalBreakInterstitialAsync()
        {
            if (MonetizationCoordinator.Current == null || session == null || session.Outcome != MatchOutcome.Won || ActiveLevelNumber <= 0)
            {
                return;
            }

            if (ActiveLevelNumber % 5 == 0)
            {
                await MonetizationCoordinator.Current.ShowRewardedAdAsync(RewardedAdPlacement.ExtraCoins);
                RefreshBoosterBadgesAndCoins();
                return;
            }

            await MonetizationCoordinator.Current.TryShowInterstitialAfterLevelAsync(ActiveLevelNumber);
        }

        private async void HandleRewardedBonusCoinsClicked()
        {
            if (awaitingAdTransition || MonetizationCoordinator.Current == null) return;
            awaitingAdTransition = true;

            try
            {
                RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
                hudView?.SetOutcomeAdFeedback("Loading test rewarded ad...");
                AdShowResult result = await MonetizationCoordinator.Current.ShowRewardedAdAsync(RewardedAdPlacement.ExtraCoins);
                hudView?.UpdateCoins(LevelSessionBridge.Progress.Coins);
                hudView?.SetOutcomeAdFeedback(result.Message, disableBonusButton: result.RewardEarned);
            }
            finally
            {
                awaitingAdTransition = false;
            }
        }

        private async void HandleRewardedContinueClicked()
        {
            if (awaitingAdTransition || session == null || !session.CanUseRewardedContinue || MonetizationCoordinator.Current == null)
            {
                return;
            }

            awaitingAdTransition = true;
            try
            {
                RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
                hudView?.SetOutcomeAdFeedback("Loading rewarded extra chance...");
                AdShowResult ad = await MonetizationCoordinator.Current.ShowRewardedAdAsync(RewardedAdPlacement.ExtraChance);
                if (!ad.RewardEarned)
                {
                    hudView?.SetOutcomeAdFeedback(ad.Message);
                    return;
                }

                HammerResult cleared = session.TryApplyRewardedContinue();
                if (!cleared.Success)
                {
                    hudView?.SetOutcomeAdFeedback("Unable to clear a trio to continue.");
                    return;
                }

                outcomeRecordedForRun = false;
                hudView?.HideOutcome();
                RuntimeServices.StateController.TryTransitionTo(GameState.Playing);
                RuntimeServices.Audio.PlaySfx(AudioCueId.BoosterUse);
                StartCoroutine(AnimateHammerSequence(cleared, animationGeneration));
            }
            finally
            {
                awaitingAdTransition = false;
            }
        }

        private void HandleSoundToggleClicked()
        {
            ILevelProgressService progress = LevelSessionBridge.Progress;
            progress.SetAudioEnabled(!progress.AudioEnabled);
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (hudView != null)
            {
                hudView.RefreshPauseToggles(progress.AudioEnabled, progress.HapticsEnabled);
            }
        }

        private void HandleHapticsToggleClicked()
        {
            ILevelProgressService progress = LevelSessionBridge.Progress;
            progress.SetHapticsEnabled(!progress.HapticsEnabled);
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            RuntimeServices.Haptics.Trigger(HapticStrength.Light);
            if (hudView != null)
            {
                hudView.RefreshPauseToggles(progress.AudioEnabled, progress.HapticsEnabled);
            }
        }

        private void HandleOutcomeReached(MatchOutcome outcome)
        {
            SetHammerTargetingMode(false);
            ClearHintHighlight();
            RefreshHudInteractability();
        }

        private void PresentOutcomeIfGameOver()
        {
            if (session == null || !session.IsGameOver || hudView == null)
            {
                return;
            }

            bool won = session.Outcome == MatchOutcome.Won;
            int stars = 0;
            int coinReward = 0;
            int streakBonusCoins = 0;
            int piggyDeposit = 0;
            bool hasNext = false;

            if (!outcomeRecordedForRun)
            {
                outcomeRecordedForRun = true;
                if (won)
                {
                    if (ActiveLevelDefinition != null)
                    {
                        stars = ActiveLevelDefinition.ComputeStars(session.MoveCount);
                        coinReward = ActiveLevelDefinition.CoinReward;
                        LevelCatalogSO catalog = levelCatalog != null ? levelCatalog : LevelSessionBridge.ActiveCatalog;
                        int total = catalog != null && catalog.TotalLevels > 0 ? catalog.TotalLevels : CuratedLevelPackBuilder.TotalLevelCount;
                        hasNext = ActiveLevelDefinition.LevelNumber < total;
                        LevelSessionBridge.Progress.CompleteLevel(ActiveLevelDefinition.LevelNumber, stars, session.MoveCount, coinReward, total);

                        if (ResolveSaveService() is ILocalSaveService save)
                        {
                            save.DepositPiggyAndAdvanceStreak(coinReward, true, out streakBonusCoins, out piggyDeposit);
                        }
                    }
                    else
                    {
                        stars = 3;
                    }

                    RuntimeServices.StateController.TryTransitionTo(GameState.LevelComplete);
                    RuntimeServices.Audio.PlaySfx(AudioCueId.LevelWin);
                    RuntimeServices.Haptics.Trigger(HapticStrength.Success);
                    RuntimeServices.Analytics?.TrackEvent(AnalyticsEventNames.LevelComplete, new Dictionary<string, string>
                    {
                        { "level", ActiveLevelNumber.ToString() },
                        { "stars", stars.ToString() },
                        { "moves", session.MoveCount.ToString() }
                    });
                }
                else
                {
                    if (ResolveSaveService() is ILocalSaveService save)
                    {
                        save.RecordLevelFailure();
                    }

                    RuntimeServices.StateController.TryTransitionTo(GameState.LevelFailed);
                    RuntimeServices.Audio.PlaySfx(AudioCueId.LevelLose);
                    RuntimeServices.Haptics.Trigger(HapticStrength.Failure);
                    RuntimeServices.Analytics?.TrackEvent(AnalyticsEventNames.LevelFailed, new Dictionary<string, string>
                    {
                        { "level", ActiveLevelNumber.ToString() },
                        { "moves", session.MoveCount.ToString() }
                    });
                }

                CloudRuntimeCoordinator.Current?.TriggerBackgroundSync();
            }

            const int CoinContinueCost = 100;
            bool canContinueWithAd = !won && session.CanUseRewardedContinue && MonetizationCoordinator.Current != null;
            bool canContinueWithCoins = !won && session.CanUseRewardedContinue && LevelSessionBridge.Progress.Coins >= CoinContinueCost;
            bool bonusCoinsAdAvailable = won && MonetizationCoordinator.Current != null;
            RefreshBoosterBadgesAndCoins();
            hudView.ShowOutcome(
                won,
                session.MoveCount,
                stars,
                coinReward,
                hasNext,
                canContinueWithAd,
                bonusCoinsAdAvailable,
                streakBonusCoins,
                piggyDeposit,
                canContinueWithCoins,
                CoinContinueCost);
        }

        private void HandleCoinContinueClicked()
        {
            const int CoinContinueCost = 100;
            if (awaitingAdTransition || session == null || !session.CanUseRewardedContinue)
            {
                return;
            }

            ILocalSaveService save = ResolveSaveService();
            if (save == null || !save.TrySpendCoinsLocally(CoinContinueCost, "tray_continue", out _))
            {
                hudView?.SetOutcomeAdFeedback($"Need {CoinContinueCost} coins to continue.");
                return;
            }

            HammerResult cleared = session.TryApplyRewardedContinue();
            if (!cleared.Success)
            {
                return;
            }

            outcomeRecordedForRun = false;
            hudView?.HideOutcome();
            RuntimeServices.StateController.TryTransitionTo(GameState.Playing);
            RuntimeServices.Audio.PlaySfx(AudioCueId.BoosterUse);
            RefreshBoosterBadgesAndCoins();
            StartCoroutine(AnimateHammerSequence(cleared, animationGeneration));
        }

        private void HandleShopClicked()
        {
            if (session == null || session.IsGameOver)
            {
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (gameplayShopModal != null)
            {
                if (MonetizationCoordinator.Current != null)
                {
                    gameplayShopModal.BindCoordinator(MonetizationCoordinator.Current);
                }
                gameplayShopModal.Show();
                return;
            }

            HandleRewardedFreeCoinsFromGameplay();
        }

        private async void HandleRewardedFreeCoinsFromGameplay()
        {
            if (awaitingAdTransition || MonetizationCoordinator.Current == null) return;
            awaitingAdTransition = true;
            try
            {
                hudView?.ShowStatusToast("Loading Free Coins ad...");
                AdShowResult res = await MonetizationCoordinator.Current.ShowRewardedAdAsync(RewardedAdPlacement.ExtraCoins);
                hudView?.ShowStatusToast(res.Message);
                RefreshBoosterBadgesAndCoins();
            }
            finally
            {
                awaitingAdTransition = false;
            }
        }

        private void HandleShopUpdated()
        {
            RefreshBoosterBadgesAndCoins();
            RefreshHudInteractability();
        }

        private void HandleExternalProgressChanged()
        {
            ApplyColorFriendlyToAllActiveTiles();
            RefreshBoosterBadgesAndCoins();
        }

        private bool TryConsumeOrPurchaseBooster(BoosterType boosterType, out bool spentCoins, out int coinCost)
        {
            spentCoins = false;
            coinCost = 0;

            ILocalSaveService save = ResolveSaveService();
            if (save == null)
            {
                return true;
            }

            EconomyService economy = CreateEconomyService(save);
            if (economy.TryConsumeOrBuyBooster(boosterType, out spentCoins, out coinCost))
            {
                CloudRuntimeCoordinator.Current?.TriggerBackgroundSync();
                return true;
            }

            int needed = economy.GetBoosterPrice(boosterType);
            hudView?.ShowStatusToast($"Need {needed} Coins for {boosterType}!");
            if (gameplayShopModal != null)
            {
                gameplayShopModal.Show();
            }
            return false;
        }

        private ILocalSaveService ResolveSaveService()
        {
            return CloudRuntimeCoordinator.Current?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);
        }

        private EconomyService CreateEconomyService(ILocalSaveService save)
        {
            return new EconomyService(save, CloudRuntimeCoordinator.Current?.EconomyConfig);
        }

        private bool IsColorFriendlyActive()
        {
            ILocalSaveService save = ResolveSaveService();
            return save != null && save.ColorFriendlyMode;
        }

        private void ApplyColorFriendlyToAllActiveTiles()
        {
            bool enabled = IsColorFriendlyActive();
            foreach (TileView view in boardViewsById.Values)
            {
                view?.SetColorFriendlyMode(enabled);
            }

            if (session != null && trayView != null)
            {
                // Tray tiles share TileView components; find via scene if needed without disrupting pool
                TileView[] allViews = FindObjectsByType<TileView>(FindObjectsSortMode.None);
                for (int i = 0; i < allViews.Length; i++)
                {
                    if (allViews[i] != null && allViews[i].gameObject.activeInHierarchy && !boardViewsById.ContainsKey(allViews[i].InstanceId))
                    {
                        allViews[i].SetColorFriendlyMode(enabled);
                    }
                }
            }
        }

        private void RefreshBoosterBadgesAndCoins()
        {
            if (hudView == null) return;

            ILocalSaveService save = ResolveSaveService();
            hudView.UpdateCoins(save != null ? save.Coins : LevelSessionBridge.Progress.Coins);

            if (save != null)
            {
                EconomyService economy = CreateEconomyService(save);
                hudView.UpdateBoosterBadges(
                    save.Undos, economy.GetBoosterPrice(BoosterType.Undo),
                    save.Hints, economy.GetBoosterPrice(BoosterType.Hint),
                    save.Shuffles, economy.GetBoosterPrice(BoosterType.Shuffle));
            }
        }

        private void TrackBoosterUsedAnalytics(string boosterName)
        {
            RuntimeServices.Analytics?.TrackEvent(AnalyticsEventNames.BoosterUsed, new Dictionary<string, string>
            {
                { "level", ActiveLevelNumber.ToString() },
                { "booster", boosterName }
            });
        }

        private void SetHammerTargetingMode(bool active)
        {
            hammerTargetingActive = active;
            if (hudView != null)
            {
                hudView.SetHammerTargetingMode(active);
            }

            foreach (TileView view in boardViewsById.Values)
            {
                if (view != null)
                {
                    view.SetHammerCandidate(active);
                }
            }
        }

        private void ClearHintHighlight()
        {
            if (activeHintTileId >= 0 && boardViewsById.TryGetValue(activeHintTileId, out TileView view) && view != null)
            {
                view.SetHintHighlight(false);
            }

            activeHintTileId = -1;
        }

        private void RefreshBoardAccessibilityAndHud()
        {
            if (session == null)
            {
                return;
            }

            session.Board.GetActiveTiles(activeBoardBuffer);
            for (int i = 0; i < activeBoardBuffer.Count; i++)
            {
                BoardTileState state = activeBoardBuffer[i];
                if (boardViewsById.TryGetValue(state.InstanceId, out TileView view) && view != null)
                {
                    bool accessible = session.IsTileAccessible(state.InstanceId);
                    view.SetBoardState(accessible);
                }
            }

            if (hudView != null)
            {
                hudView.SetHeader(ResolveHeaderTitle(), session.Board.RemainingCount, session.MoveCount);
                RefreshBoosterBadgesAndCoins();
                hudView.HideOutcome();
                RefreshHudInteractability();
                if (session.MoveCount > 0)
                {
                    hudView.SetHardLevelBannerVisible(false);
                }
            }
        }

        private string ResolveHeaderTitle()
        {
            if (ActiveLevelDefinition != null)
            {
                return $"Level {ActiveLevelDefinition.LevelNumber}";
            }

            return "Tile Explorer";
        }

        private void RefreshHudInteractability()
        {
            if (hudView == null || session == null)
            {
                return;
            }

            bool canInteract = !isPaused && !session.IsGameOver && !session.InputLock.IsLocked;
            hudView.UpdateBoosterInteractability(
                canInteract,
                session.CanUndo,
                session.Board.RemainingCount >= 2,
                session.Board.RemainingCount >= 1);
        }

        private void ClearAllActiveViews()
        {
            if (session != null)
            {
                session.OutcomeReached -= HandleOutcomeReached;
            }

            foreach (TileView view in boardViewsById.Values)
            {
                if (view != null)
                {
                    tilePool?.Release(view);
                }
            }

            boardViewsById.Clear();
            if (trayView != null)
            {
                trayView.ClearAll(view => tilePool?.Release(view));
            }
        }
    }
}
