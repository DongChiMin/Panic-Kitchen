using UnityEngine;
using PanicKitchen.Core;
using UnityEngine.SceneManagement;
namespace PanicKitchen.Menu.Core
{
    public sealed class BootstrapController : Singleton<BootstrapController>
    {
        [SerializeField] private PanicKitchen.Menu.Runtime.IntroController intro;

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            InitializeCoreSystems();
            if (intro != null) intro.Play(LoadMainMenu);
            else LoadMainMenu();
        }

        private void InitializeCoreSystems()
        {
            AudioManager.Instance?.Initialize();
        }

        private void LoadMainMenu()
        {
            GameFlowManager.Instance?.GoToMainMenuAsync();
        }
    }
}
