using UnityEngine;
using PanicKitchen.Core;
using UnityEngine.SceneManagement;
namespace PanicKitchen.Menu.Core
{
    public sealed class BootstrapController : Singleton<BootstrapController>
    {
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
            AudioManager.Instance?.Initialize();
        }

        private void LoadMainMenu()
        {
            GameFlowManager.Instance?.GoToMainMenu();
        }
    }
}
