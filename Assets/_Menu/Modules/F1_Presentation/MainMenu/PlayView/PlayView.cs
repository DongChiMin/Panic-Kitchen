using UnityEngine;
using UnityEngine.UI;


namespace PanicKitchen.Menu.Presentation
{
    public class PlayView : MonoBehaviour
    {
        [SerializeField] private Button joinLobbyBtn;
        [SerializeField] private Button createLobbyBtn;
        [SerializeField] private Button backBtn;

        public Button JoinLobbyBtn => joinLobbyBtn;
        public Button CreateLobbyBtn => createLobbyBtn;
        public Button BackBtn => backBtn;
    }

}
