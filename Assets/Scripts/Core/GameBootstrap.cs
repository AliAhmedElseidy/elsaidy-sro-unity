using Elsaidy.Sro.Controls;
using Elsaidy.Sro.Net;
using Elsaidy.Sro.UI;
using Elsaidy.Sro.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Elsaidy.Sro.Core
{
    /// <summary>
    /// Automatic entry point so the app boots cleanly even from an empty scene.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        private static GameBootstrap _instance;

        public SroApiClient Api { get; private set; }
        public SroWsClient Ws { get; private set; }
        public AssetCacheManager Cache { get; private set; }
        public JanganWorldLoader JanganLoader { get; private set; }
        public CharacterPreview3D Preview3D { get; private set; }
        public WorldManager World { get; private set; }
        public TouchControls Controls { get; private set; }
        public RuntimeUI UI { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (_instance != null) return;

            var existing = FindObjectOfType<GameBootstrap>();
            if (existing != null)
            {
                _instance = existing;
                return;
            }

            var root = new GameObject("[ElsaidyApp]");
            DontDestroyOnLoad(root);
            _instance = root.AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            Application.runInBackground = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            // Run #44 Fix 1 (41194.jpg): Set sky-blue camera clear BEFORE patching starts so Dragon Statue sky is never solid white.
            var bootCam = Camera.main;
            if (bootCam != null)
            {
                bootCam.clearFlags = CameraClearFlags.SolidColor;
                bootCam.backgroundColor = new Color(0.37f, 0.49f, 0.64f, 1f);
            }

            try { EnsureEventSystem(); }
            catch (System.Exception ex) { Debug.LogError($"[GameBootstrap] EventSystem init failed: {ex.Message}"); }

            Api = gameObject.AddComponent<SroApiClient>();
            Ws = gameObject.AddComponent<SroWsClient>();
            Cache = gameObject.AddComponent<AssetCacheManager>();
            JanganLoader = gameObject.AddComponent<JanganWorldLoader>();
            Preview3D = gameObject.AddComponent<CharacterPreview3D>();
            Controls = gameObject.AddComponent<TouchControls>();
            World = gameObject.AddComponent<WorldManager>();
            UI = gameObject.AddComponent<RuntimeUI>();

            string startupError = null;
            try { JanganLoader.Initialize(Cache); }
            catch (System.Exception ex)
            {
                startupError = $"JanganLoader init failed: {ex.Message}";
                Debug.LogException(ex);
            }

            try { Preview3D.Initialize(Cache); }
            catch (System.Exception ex) { Debug.LogWarning($"[GameBootstrap] Preview3D init warning: {ex.Message}"); }

            try { World.Initialize(Ws, Controls, Cache, JanganLoader); }
            catch (System.Exception ex)
            {
                startupError = startupError ?? $"World init failed: {ex.Message}";
                Debug.LogException(ex);
            }

            try { UI.Initialize(Api, Ws, World, Controls, JanganLoader, Cache, Preview3D); }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
            }

            if (!string.IsNullOrEmpty(startupError) && UI != null)
            {
                UI.ShowFatalError(startupError);
            }
        }

        private static void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;

            var esGo = new GameObject("EventSystem");
            DontDestroyOnLoad(esGo);
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
        }
    }
}
