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
        [SerializeField] private TMP_Text txt_memberCount;
        [SerializeField] private Image timeLifeBar;

        [Header("Buttons")]
        [SerializeField] private Button btn_accept;
        [SerializeField] private Button btn_reject;
        [SerializeField] private Button btn_avatar;

        public LobbyInviteDto Data { get; private set; }

        public Button Btn_Accept => btn_accept;
        public Button Btn_Reject => btn_reject;
        public Button Btn_Avatar => btn_avatar;
        public TMP_Text TXT_PlayerName => txt_playerName;
        public TMP_Text TXT_LobbyId => txt_lobbyId;
        public TMP_Text TXT_MemberCount => txt_memberCount;
        public Image TimeLifeBar => timeLifeBar;

        private void Awake()
        {
            AutoFindReferences();
        }

        public void AutoFindReferences()
        {
            if (txt_playerName == null)
                txt_playerName = transform.Find("Item/PlayerName")?.GetComponent<TMP_Text>();

            if (txt_lobbyId == null)
                txt_lobbyId = transform.Find("Item/LobbyID/IDText")?.GetComponent<TMP_Text>();

            if (txt_memberCount == null)
                txt_memberCount = transform.Find("Item/MemberCount")?.GetComponent<TMP_Text>();

            if (btn_avatar == null)
                btn_avatar = transform.Find("Item/AvatarBorder/AvatarMask/Avatar")?.GetComponent<Button>();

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

        // Thanh thời gian: xanh lá -> đỏ khi sắp hết. Co theo scale X (pivot bên trái) nên không cần sprite Filled.
        private static readonly Color BarFull = new Color(0.45f, 0.78f, 0.22f);
        private static readonly Color BarLow = new Color(0.90f, 0.28f, 0.20f);

        public void SetTimeLife(float normalizedValue)
        {
            if (timeLifeBar == null) return;
            float value = Mathf.Clamp01(normalizedValue);
            timeLifeBar.rectTransform.localScale = new Vector3(value, 1f, 1f);
            timeLifeBar.color = Color.Lerp(BarLow, BarFull, Mathf.Clamp01(value * 3f)); // đỏ hẳn khi còn <= 1/3 thời gian
        }

        public void Bind(LobbyInviteDto data)
        {
            Data = data;
            AutoFindReferences();

            if (txt_playerName != null)
                txt_playerName.text = !string.IsNullOrEmpty(data.SenderName) ? data.SenderName : "Player";

            if (txt_lobbyId != null)
                txt_lobbyId.text = $"#{data.LobbyCode}";

            int max = data.MaxMembers > 0 ? data.MaxMembers : 4;
            bool full = data.CurrentMembers >= max;
            if (txt_memberCount != null)
            {
                txt_memberCount.text = full ? "FULL" : $"{data.CurrentMembers}/{max}";
                txt_memberCount.color = full ? new Color(0.80f, 0.22f, 0.18f) : new Color(0.36f, 0.22f, 0.11f);
            }
            // Phòng đầy thì không thể nhận lời mời: ẩn Accept (nút Decline tự dồn sang phải).
            // Đã ở sẵn trong phòng đó (lời mời vào chính phòng mình), hoặc người xin vào đã có mặt trong phòng: không cần Accept.
            bool alreadyTogether = data.IsJoinRequest
                ? PanicKitchen.Menu.Core.LobbyNetworkManager.IsMember(data.SenderId)
                : !string.IsNullOrEmpty(data.LobbyCode) &&
                  string.Equals(data.LobbyCode, PanicKitchen.Menu.Data.LobbyData.Instance.LobbyCode, System.StringComparison.OrdinalIgnoreCase);
            if (btn_accept != null)
            {
                btn_accept.gameObject.SetActive(!full && !alreadyTogether);
                btn_accept.interactable = true;
            }

            // Xin vào phòng: không cần chip mã phòng + số lượng, thay bằng một dòng mô tả.
            bool request = data.IsJoinRequest;
            SetActive("Item/LobbyID", !request);
            SetActive("Item/MemberArea", !request);
            var requestText = transform.Find("Item/RequestText")?.GetComponent<TMP_Text>();
            if (requestText != null)
            {
                requestText.gameObject.SetActive(request);
                requestText.text = full ? "Room is full" : "Wants to join";
                requestText.color = full ? new Color(0.80f, 0.22f, 0.18f) : new Color(0.36f, 0.22f, 0.11f);
            }
        }

        private void SetActive(string path, bool value)
        {
            var target = transform.Find(path);
            if (target != null) target.gameObject.SetActive(value);
        }
    }
}
