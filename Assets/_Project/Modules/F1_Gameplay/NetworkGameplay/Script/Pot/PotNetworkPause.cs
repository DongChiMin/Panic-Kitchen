using UnityEngine;
using Unity.Netcode;

namespace PanicKitchen.Network.Gameplay
{
    public class PotNetworkPause : NetworkBehaviour
    {
        [SerializeField] private PotNetworkAdapter _potNetworkAdapter;
        [SerializeField] private GamePauseEvent _gamePauseEvent;
        [SerializeField] private GamePauseEvent _gameResumeEvent;

        private bool _wasCookingBeforePause = false;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _gamePauseEvent.Register(HandlePotPause);
            _gameResumeEvent.Register(HandlePotResume);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _gamePauseEvent.Unregister(HandlePotPause);
            _gameResumeEvent.Unregister(HandlePotResume);
        }

        private void HandlePotPause()
        {
            if (!IsServer) return; // tiến độ nấu do server ghi
            _wasCookingBeforePause = _potNetworkAdapter.IsCooking;

            _potNetworkAdapter.Server_StopCooking();
        }

        private void HandlePotResume()
        {
            if (!IsServer) return;
            if(_wasCookingBeforePause)
            {
                _wasCookingBeforePause = false;
                _potNetworkAdapter.Server_StartCooking();
            }
        }
    }
}