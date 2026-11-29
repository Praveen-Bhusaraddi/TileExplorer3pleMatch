using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TileExplorer.Core
{
    /// <summary>
    /// Initializes baseline runtime configuration and transitions from Bootstrap to the initial scene.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private static GameBootstrap activeInstance;

        [SerializeField]
        private AppConfig appConfig;

        [SerializeField]
        private bool loadInitialSceneOnStart = true;

        public IGameStateController StateController { get; private set; }

        private void Awake()
        {
            if (activeInstance != null && activeInstance != this)
            {
                Destroy(gameObject);
                return;
            }

            activeInstance = this;
            DontDestroyOnLoad(gameObject);

            AppRuntimeDefaults.Apply(appConfig);
            StateController = new GameStateController(GameState.Bootstrapping);
            RuntimeServices.StateController = StateController;
        }

        private IEnumerator Start()
        {
            if (!loadInitialSceneOnStart)
            {
                yield break;
            }

            string targetScene = appConfig != null ? appConfig.InitialSceneName : "TileTest";
            if (string.IsNullOrWhiteSpace(targetScene))
            {
                Debug.LogError("[GameBootstrap] Initial scene name is empty.");
                yield break;
            }

            GameState targetState = ResolveStateForScene(targetScene);
            if (SceneManager.GetActiveScene().name == targetScene)
            {
                StateController.TryTransitionTo(targetState);
                yield break;
            }

            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Single);
            if (loadOperation == null)
            {
                Debug.LogError($"[GameBootstrap] Failed to start loading scene '{targetScene}'. Verify it is added to Build Settings.");
                yield break;
            }

            while (!loadOperation.isDone)
            {
                yield return null;
            }

            StateController.TryTransitionTo(targetState);
        }

        private static GameState ResolveStateForScene(string sceneName)
        {
            switch (sceneName)
            {
                case "MainMenu": return GameState.MainMenu;
                case "LevelMap": return GameState.LevelMap;
                case "Gameplay": return GameState.Playing;
                default: return GameState.TestSandbox;
            }
        }

        private void OnDestroy()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
            }
        }
    }
}
