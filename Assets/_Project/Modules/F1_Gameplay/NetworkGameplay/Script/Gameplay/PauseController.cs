using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class PauseController : NetworkBehaviour
    {
        [SerializeField] private GamePauseEvent _gamePauseEvent;
        [SerializeField] private GamePauseEvent _gameResumeEvent;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _gamePauseEvent.Register(HandleGamePause);
            _gameResumeEvent.Register(HandleGameResume);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _gamePauseEvent.Unregister(HandleGamePause);
            _gameResumeEvent.Unregister(HandleGameResume);
        }

        private void HandleGamePause()
        {
            Time.timeScale = 0f;
        }

        private void HandleGameResume()
        {
            Time.timeScale = 1f;
        }
    }
}