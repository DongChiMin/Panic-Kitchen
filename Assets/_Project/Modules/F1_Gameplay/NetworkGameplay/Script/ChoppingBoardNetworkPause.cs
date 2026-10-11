using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class ChoppingBoardNetworkPause : NetworkBehaviour
    {
        [SerializeField] private ChoppingBoard _choppingBoard;
        [SerializeField] private GamePauseEvent _gamePauseEvent;
        [SerializeField] private GamePauseEvent _gameResumeEvent;

        private bool _wasInteractingBeforePause = false;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _gamePauseEvent.Register(HandleChoppingBoardPause);
            _gameResumeEvent.Register(HandleChoppingBoardResume);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _gamePauseEvent.Unregister(HandleChoppingBoardPause);
            _gameResumeEvent.Unregister(HandleChoppingBoardResume);
        }

        private void HandleChoppingBoardPause()
        {
            _wasInteractingBeforePause = _choppingBoard.IsInteracting;

            _choppingBoard.Server_StopInteract();
        }

        private void HandleChoppingBoardResume()
        {
            if(_wasInteractingBeforePause)
            {
                _choppingBoard.Server_StartInteract();
                _wasInteractingBeforePause = false;
            }
        }
    }
}