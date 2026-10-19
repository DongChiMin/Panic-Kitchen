using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Presentation
{
    public class InviteItemView : MonoBehaviour
    {
        [Header("Texts")]
        [SerializeField] private TMP_Text txt_playerName;
        [SerializeField] private TMP_Text txt_lobbyId;
        [SerializeField] private TMP_Text txt_status;
        [SerializeField] private TMP_Text txt_memberCount;
        [SerializeField] private Image timeLifeBar;

        [Header("Buttons")]
        [SerializeField] private Button btn_accept;
        [SerializeField] private Button btn_reject;

        public LobbyInviteDto Data { get; private set; }

        public Button Btn_Accept => btn_accept;
        public Button Btn_Reject => btn_reject;
        public TMP_Text TXT_PlayerName => txt_playerName;
        public TMP_Text TXT_LobbyId => txt_lobbyId;
        public TMP_Text TXT_Status => txt_status;
        public TMP_Text TXT_MemberCount => txt_memberCount;
        public Image TimeLifeBar => timeLifeBar;

        private void Awake()
        {
            AutoFindReferences();
        }

        public void AutoFindReferences()
        {
            if (txt_playerName == null)
                txt_playerName = transform.Find("PlayerName")?.GetComponent<TMP_Text>();

            if (txt_lobbyId == null)
                txt_lobbyId = transform.Find("LobbyID")?.GetComponent<TMP_Text>();

            if (txt_status == null)
                txt_status = transform.Find("Status")?.GetComponent<TMP_Text>();

            if (txt_memberCount == null)
                txt_memberCount = transform.Find("MemberCount")?.GetComponent<TMP_Text>();

            if (timeLifeBar == null)
            {
                timeLifeBar = transform.Find("TimeBar")?.GetComponent<Image>()
                           ?? transform.Find("TimelifeBar")?.GetComponent<Image>();
            }

            if (btn_accept == null)
            {
                btn_accept = transform.Find("Btn_Accept (1)")?.GetComponent<Button>()
                          ?? transform.Find("Btn_Accept")?.GetComponent<Button>();
            }

            if (btn_reject == null)
            {
                btn_reject = transform.Find("Btn_Reject (1)")?.GetComponent<Button>()
                          ?? transform.Find("Btn_Reject")?.GetComponent<Button>();
            }
        }

        public void SetTimeLife(float normalizedValue)
        {
            if (timeLifeBar != null) timeLifeBar.fillAmount = Mathf.Clamp01(normalizedValue);
        }

        public void Bind(LobbyInviteDto data)
        {
            Data = data;
            AutoFindReferences();

            if (txt_playerName != null)
                txt_playerName.text = !string.IsNullOrEmpty(data.SenderName) ? data.SenderName : "Player";

            if (txt_lobbyId != null)
                txt_lobbyId.text = $"ID: {data.LobbyCode}";

            if (txt_status != null)
            {
                txt_status.text = !string.IsNullOrEmpty(data.StatusLobby) ? data.StatusLobby : "Pending";
                txt_status.color = Color.red;
            }

            if (txt_memberCount != null)
            {
                int max = data.MaxMembers > 0 ? data.MaxMembers : 4;
                txt_memberCount.text = $"{data.CurrentMembers}/{max}";
            }
        }
    }
}
