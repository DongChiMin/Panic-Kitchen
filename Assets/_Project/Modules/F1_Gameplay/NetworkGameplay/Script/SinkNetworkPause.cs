using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class SinkNetworkPause : NetworkBehaviour
    {
        [SerializeField] private SinkNetworkAdapter _sinkNetworkAdapter;
        [SerializeField] private GamePauseEvent _gamePauseEvent;
        [SerializeField] private GamePauseEvent _gameResumeEvent;

        private bool _wasInteractingBeforePause = false;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _gamePauseEvent.Register(HandleSinkPause);
            _gameResumeEvent.Register(HandleSinkResume);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _gamePauseEvent.Unregister(HandleSinkPause);
            _gameResumeEvent.Unregister(HandleSinkResume);
        }

        private void HandleSinkPause()
        {
            if(!IsServer) return;

            _wasInteractingBeforePause = _sinkNetworkAdapter.IsInteracting;

            _sinkNetworkAdapter.Server_StopInteract();
        }

        private void HandleSinkResume()
        {
            if(!IsServer) return;

            if(_wasInteractingBeforePause)
            {
                _sinkNetworkAdapter.Server_StartInteract();
                _wasInteractingBeforePause = false;
            }
        }
    }
}