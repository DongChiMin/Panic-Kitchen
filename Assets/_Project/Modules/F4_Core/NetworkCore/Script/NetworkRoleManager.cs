using Unity.Netcode;
using PanicKitchen.Core;

namespace PanicKitchen.Network.Core
{
    public class NetworkRoleManager : Singleton<NetworkRoleManager>
    {
        public void StartHost()
        {
            NetworkManager.Singleton.StartHost();
        }

        public void StartClient()
        {
            NetworkManager.Singleton.StartClient();
        }

        public void StartServer()
        {
            NetworkManager.Singleton.StartServer();
        }
    }
}