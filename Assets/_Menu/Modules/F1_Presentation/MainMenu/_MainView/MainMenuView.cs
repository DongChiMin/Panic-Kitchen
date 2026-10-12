using UnityEngine;
using UnityEngine.UI;
using TMPro;


namespace PanicKitchen.Menu.Presentation
{
    public class MainMenuView : MonoBehaviour
    {
        [Header("PlayGroup")]
        [SerializeField] private Button btn_CreateLobby;
        [SerializeField] private Button btn_JoinLobby;
    
        [Header("ExtendGroup")]
        [SerializeField] private Button btn_Account;
        [SerializeField] private Button btn_Setting;
        [SerializeField] private Button btn_FriendList;
        [SerializeField] private Button btn_Notification;
        [SerializeField] private Button btn_Exit;

        [Header("ProfileGroup")]
        [SerializeField] private TMP_Text txt_PlayerName;
        [SerializeField] private TMP_Text txt_Email;
        [SerializeField] private Image img_Avatar;
        [SerializeField] private Button btn_Profile;
        [SerializeField] private Button btn_Logout;
        [SerializeField] private Button btn_LeaderBoard;

        public Button BTN_CreateLobby => btn_CreateLobby;
        public Button BTN_JoinLobby => btn_JoinLobby;
        public Button BTN_Account => btn_Account;
        public Button BTN_Setting => btn_Setting;
        public Button BTN_FriendList => btn_FriendList;
        public Button BTN_Notification => btn_Notification;
        public Button BTN_Exit => btn_Exit;
        public Button BTN_Profile => btn_Profile;
        public Button BTN_Logout => btn_Logout;
        public Button BTN_LeaderBoard => btn_LeaderBoard;
        
        public TMP_Text TXT_PlayerName => txt_PlayerName;
        public TMP_Text TXT_Email => txt_Email;
        public Image IMG_Avatar => img_Avatar;
    }
}
