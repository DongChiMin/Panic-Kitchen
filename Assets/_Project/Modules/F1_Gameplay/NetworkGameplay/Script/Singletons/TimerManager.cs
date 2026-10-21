
using Unity.Netcode;

namespace PanicKitchen.Network.Gameplay
{
    public class TimerManager : NetworkBehaviour
    {
        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
        }
    }
}