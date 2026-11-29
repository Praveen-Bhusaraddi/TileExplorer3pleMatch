using System.Collections;
using System.Collections.Generic;
using TileExplorer.Audio;
using TileExplorer.Backend;
using TileExplorer.Board;
using TileExplorer.Boosters;
using TileExplorer.Core;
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

                // Never show banner ads during active gameplay (Spec Section 8.1)
                MonetizationCoordinator.Current.RefreshBannerForScreen(false);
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
        }

        private void OnDisable()
        {
            pointerPressAction?.Disable();
            pointerPositionAction?.Disable();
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
            }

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
            hudView.SoundToggleClicked += HandleSoundToggleClicked;
            hudView.HapticsToggleClicked += HandleHapticsToggleClicked;
            hudView.RewardedBonusCoinsClicked += HandleRewardedBonusCoinsClicked;
            hudView.RewardedContinueClicked += HandleRewardedContinueClicked;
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
            hudView.SoundToggleClicked -= HandleSoundToggleClicked;
            hudView.HapticsToggleClicked -= HandleHapticsToggleClicked;
            hudView.RewardedBonusCoinsClicked -= HandleRewardedBonusCoinsClicked;
            hudView.RewardedContinueClicked -= HandleRewardedContinueClicked;
        }

        private void SpawnBoardViews()
        {
            if (tilePool == null)
            {
                Debug.LogError("[GameplaySceneController] Cannot spawn board tiles because tilePrefab is missing.");
                return;
            }

            Vector3 origin = boardOriginTransform != null ? boardOriginTransform.position : Vector3.zero;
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
                view.transform.position = BoardCoordinateMapper.ToWorldPosition(state, origin);
                view.transform.rotation = Quaternion.identity;
                boardViewsById[state.InstanceId] = view;
            }
        }

        private void HandlePointerPressed()
        {
            if (isPaused || session == null || session.IsGameOver || session.InputLock.IsLocked || mainCamera == null || pointerPositionAction == null)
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
            if (isPaused || session == null || session.IsGameOver || session.InputLock.IsLocked)
            {
                return;
            }

            SetHammerTargetingMode(false);
            HintResult hint = session.TryUseHint();
            if (!hint.Success)
            {
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.BoosterUse);
            RuntimeServices.Haptics.Trigger(HapticStrength.Light);
            TrackBoosterUsedAnalytics("hint");
            ClearHintHighlight();
            activeHintTileId = hint.SuggestedInstanceId;
            if (boardViewsById.TryGetValue(activeHintTileId, out TileView hintView))
            {
                hintView.SetHintHighlight(true);
            }
        }

        private void HandleUndoClicked()
        {
            if (isPaused || session == null || session.IsGameOver || session.InputLock.IsLocked)
            {
                return;
            }

            SetHammerTargetingMode(false);
            ClearHintHighlight();

            UndoResult undo = session.TryUseUndo();
            if (!undo.Success)
            {
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.BoosterUse);
            RuntimeServices.Haptics.Trigger(HapticStrength.Light);
            TrackBoosterUsedAnalytics("undo");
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
                    Vector3 origin = boardOriginTransform != null ? boardOriginTransform.position : Vector3.zero;
                    Vector3 boardPos = BoardCoordinateMapper.ToWorldPosition(tileState, origin);
                    boardViewsById[undo.RestoredInstanceId] = restoredView;

                    bool finished = false;
                    restoredView.AnimateMoveTo(
                        boardPos,
                        Quaternion.identity,
                        Vector3.one,
                        undoReturnDuration,
                        arcHeight: 0.38f,
                        onComplete: () => finished = true);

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
            if (isPaused || session == null || session.IsGameOver || session.InputLock.IsLocked)
            {
                return;
            }

            SetHammerTargetingMode(false);
            ClearHintHighlight();

            ShuffleResult result = session.TryUseShuffle();
            if (!result.Success)
            {
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.BoosterUse);
            RuntimeServices.Haptics.Trigger(HapticStrength.Medium);
            TrackBoosterUsedAnalytics("shuffle");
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

            bool canContinueWithAd = !won && session.CanUseRewardedContinue && MonetizationCoordinator.Current != null;
            bool bonusCoinsAdAvailable = won && MonetizationCoordinator.Current != null;
            hudView.UpdateCoins(LevelSessionBridge.Progress.Coins);
            hudView.ShowOutcome(won, session.MoveCount, stars, coinReward, hasNext, canContinueWithAd, bonusCoinsAdAvailable);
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
                hudView.UpdateCoins(LevelSessionBridge.Progress.Coins);
                hudView.HideOutcome();
                RefreshHudInteractability();
            }
        }

        private string ResolveHeaderTitle()
        {
            if (ActiveLevelDefinition != null)
            {
                return $"Level {ActiveLevelDefinition.LevelNumber}  •  {ActiveLevelDefinition.DisplayName}";
            }

            return "Tile Explorer  •  Sandbox";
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
