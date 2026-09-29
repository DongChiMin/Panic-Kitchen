using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PanicKitchen.UI
{
    public sealed class BootstrapController : Singleton<BootstrapController>
    {
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void ConfigureMenuPlayMode()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= OnEditorPlayModeChanged;
            UnityEditor.EditorApplication.playModeStateChanged += OnEditorPlayModeChanged;
        }

        private static void OnEditorPlayModeChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state != UnityEditor.PlayModeStateChange.ExitingEditMode) return;
            const string bootstrapPath = "Assets/_Menu/Scenes/Bootstrap_Scene.unity";
            string path = SceneManager.GetActiveScene().path;
            var startScene = UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene;
            if (startScene != null && UnityEditor.AssetDatabase.GetAssetPath(startScene) != bootstrapPath)
                return;
            bool isMenu = path == "Assets/_Menu/Scenes/MainMenu_Scene.unity"
                || path == "Assets/_Menu/Scenes/Lobby_Scene.unity" || path == bootstrapPath;
            UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = isMenu
                ? UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(bootstrapPath) : null;
        }
#endif

        [Header("Global UI Panels")]
        [SerializeField] private GameObject settingPanel;
        [SerializeField] private GameObject controlPanel;

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            InitializeCoreSystems();
            LoadMainMenu();
        }

        private void InitializeCoreSystems()
        {
            if (settingPanel != null) settingPanel.SetActive(false);
            if (controlPanel != null) controlPanel.SetActive(false);

            AudioManager.Instance?.Initialize();
        }

        private void LoadMainMenu()
        {
            GameFlowManager.Instance?.GoToMainMenu();
        }
    }
}
