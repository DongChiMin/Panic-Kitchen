using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace PanicKitchen.Menu.Presentation
{
    public class ProfileView : BasePanel
    {
        [Header("View")]
        // Private
        [SerializeField] private TMP_Text txt_playerName;
        [SerializeField] private TMP_Text txt_playerDesc;
        [SerializeField] private Image img_playerAvt;

        // Process
        [SerializeField] private TMP_Text txt_maxLv;
        [SerializeField] private TMP_Text txt_totalPlayed;
        [SerializeField] private TMP_Text txt_totalStar;

        [Header("Edit")]
        [SerializeField] private TMP_InputField if_setname;
        [SerializeField] private TMP_InputField if_setdesc;

        [Header("Button")]
        [SerializeField] private Button btn_back;
        // User
        [SerializeField] private Button btn_edit;
        [SerializeField] private TMP_Text txt_btnEdit;
        [SerializeField] private Button btn_account;
        [SerializeField] private Button btn_setAvatar;
        // Others
        [SerializeField] private Button btn_Action;
        [SerializeField] private TMP_Text txt_Action;   
        // Invite
        [SerializeField] private Button btn_Invite;

        [Header("Mode")]
        [SerializeField] private GameObject viewMode;
        [SerializeField] private GameObject editMode;
        [SerializeField] private GameObject UserModeButton;
        [SerializeField] private GameObject OtherModeButton;

        // View
        public TMP_Text TXT_PlayerName => txt_playerName;
        public TMP_Text TXT_PlayerDesc => txt_playerDesc;
        public Image IMG_PlayerAvt => img_playerAvt;

        // Process
        public TMP_Text TXT_MaxLv => txt_maxLv;
        public TMP_Text TXT_TotalPlayed => txt_totalPlayed;
        public TMP_Text TXT_TotalStar => txt_totalStar;

        // Edit
        public TMP_InputField IF_Setname => if_setname;
        public TMP_InputField IF_Setdesc => if_setdesc;

        // Button
        public Button BTN_Back => btn_back;
        // User
        public Button BTN_Edit => btn_edit;
        public TMP_Text TXT_BtnEdit => txt_btnEdit;
        public Button BTN_Account => btn_account;
        public Button BTN_SetAvatar => btn_setAvatar;

        // Others
        public Button BTN_Action => btn_Action;
        public TMP_Text TXT_Action => txt_Action;

        // Invite
        public Button BTN_Invite => btn_Invite;

        // Mode
        public GameObject VIEW_Mode => viewMode;
        public GameObject EDIT_Mode => editMode;
        public GameObject USER_ModeButton => UserModeButton;
        public GameObject OTHER_ModeButton => OtherModeButton;

        public void SetViewModeData(string playerName, string desc)
        {
            if (if_setname != null) if_setname.text = playerName;
            if (if_setdesc != null) if_setdesc.text = desc;
        }

        public void SetOthers (bool isFriend)
        {
            txt_Action.text = (isFriend)? "UNFRIEND" : "ADD FRIEND";
        }

        public void SetMode (bool isEdit)
        {
            txt_btnEdit.text = (isEdit) ? "SAVE" : "EDIT";
        }
    }

}
