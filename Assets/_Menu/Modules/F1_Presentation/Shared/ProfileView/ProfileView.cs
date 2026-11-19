using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace PanicKitchen.Menu.Presentation
{
    public class ProfileView : BasePanel
    {
        public const string DefaultDescription = "Ready to cook up some chaos in the kitchen!";

        [Header("View")]
        [SerializeField] private TMP_Text txt_playerName;
        [SerializeField] private TMP_Text txt_playerDesc;
        [SerializeField] private Image img_playerAvt;

        // Process
        [SerializeField] private TMP_Text txt_maxLv;
        [SerializeField] private TMP_Text txt_totalPlayed;
        [SerializeField] private TMP_Text txt_totalStar;

        [Header("Button")]
        [SerializeField] private Button btn_back;
        // User
        [SerializeField] private Button btn_edit;
        [SerializeField] private Button btn_account;
        // Others
        [SerializeField] private Button btn_Action;
        [SerializeField] private TMP_Text txt_Action;
        // Invite
        [SerializeField] private Button btn_Invite;

        [Header("Others")]
        [SerializeField] private TMP_Text txt_status;
        [SerializeField] private ActionSkin addFriendSkin;
        [SerializeField] private ActionSkin cancelRequestSkin;
        [SerializeField] private ActionSkin unfriendSkin;

        [System.Serializable]
        public class ActionSkin
        {
            public Sprite sprite;
            public SpriteState state;
        }

        [Header("Mode")]
        [SerializeField] private GameObject UserModeButton;
        [SerializeField] private GameObject OtherModeButton;

        public TMP_Text TXT_PlayerName => txt_playerName;
        public TMP_Text TXT_PlayerDesc => txt_playerDesc;
        public Image IMG_PlayerAvt => img_playerAvt;

        public TMP_Text TXT_MaxLv => txt_maxLv;
        public TMP_Text TXT_TotalPlayed => txt_totalPlayed;
        public TMP_Text TXT_TotalStar => txt_totalStar;

        public Button BTN_Back => btn_back;
        public Button BTN_Edit => btn_edit;
        public Button BTN_Account => btn_account;
        public Button BTN_Action => btn_Action;
        public TMP_Text TXT_Action => txt_Action;
        public Button BTN_Invite => btn_Invite;

        public GameObject USER_ModeButton => UserModeButton;
        public GameObject OTHER_ModeButton => OtherModeButton;

        /// <summary>Mô tả trống => hiện câu mặc định (mờ) để khung không bị trống.</summary>
        public void SetDescription(string desc)
        {
            if (txt_playerDesc == null) return;
            bool empty = string.IsNullOrWhiteSpace(desc);
            txt_playerDesc.text = empty ? DefaultDescription : desc;
            txt_playerDesc.alpha = empty ? 0.6f : 1f;
        }

        public void SetOthers (bool isFriend, bool requestSent = false)
        {
            if (txt_Action == null) return;
            txt_Action.text = isFriend ? "UNFRIEND" : requestSent ? "CANCEL REQUEST" : "ADD FRIEND";
            ApplySkin(isFriend ? unfriendSkin : requestSent ? cancelRequestSkin : addFriendSkin);
        }

        private void ApplySkin(ActionSkin skin)
        {
            if (btn_Action == null || skin == null || skin.sprite == null) return;
            if (btn_Action.targetGraphic is Image image) image.sprite = skin.sprite;
            btn_Action.spriteState = skin.state;
        }

        /// <summary>Hiện trạng thái online/offline của người chơi khác (ẩn khi xem profile của mình).</summary>
        public void SetOnlineStatus(string status, bool visible)
        {
            if (txt_status == null) return;
            // Backend trả "Hidden" cho người chưa kết bạn → không hiện trạng thái.
            if (string.Equals(status, "Hidden", System.StringComparison.OrdinalIgnoreCase)) visible = false;
            txt_status.gameObject.SetActive(visible);
            if (!visible) return;
            switch ((status ?? "").ToLowerInvariant())
            {
                case "online": txt_status.text = "Online"; txt_status.color = new Color(0.22f, 0.58f, 0.14f); break;
                case "inlobby": txt_status.text = "In Lobby"; txt_status.color = new Color(0.55f, 0.3f, 0.75f); break;
                case "ingame": txt_status.text = "Playing"; txt_status.color = new Color(0.2f, 0.4f, 0.85f); break;
                default: txt_status.text = "Offline"; txt_status.color = new Color(0.55f, 0.5f, 0.45f); break;
            }
        }
    }

}
