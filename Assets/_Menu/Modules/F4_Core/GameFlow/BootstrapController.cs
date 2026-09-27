using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PanicKitchen.UI
{
    public sealed class BootstrapController : Singleton<BootstrapController>
    {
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
