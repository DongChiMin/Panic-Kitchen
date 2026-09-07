using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.UI
{
    public class NetworkRolePanel : MonoBehaviour
    {
        public Button BtnStartHost => btnStartHost;
        public Button BtnStartClient => btnStartClient;
        public Button BtnStartServer => btnStartServer;

        [SerializeField] private Button btnStartHost;
        [SerializeField] private Button btnStartClient;
        [SerializeField] private Button btnStartServer;
    }
}
