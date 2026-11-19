using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Presentation
{
    public enum PlayerItemMode
    {
        Other,
        Friend,
        Invite
    }

    public class PlayerItemView : MonoBehaviour
    {
        [Header("Info")]
        [SerializeField] private TMP_Text txt_PlayerName;
        [SerializeField] private TMP_Text txt_Status;

        [Header("Button")]
        [SerializeField] private Button btn_JoinLobby;
        [SerializeField] private Button btn_Avatar;
        [SerializeField] private Button btn_Invite;
        [SerializeField] private GameObject buttonGroup;
        [SerializeField] private GameObject relationshipGroup;
        [SerializeField] private TMP_Text relationshipText;
        [SerializeField] private Button btn_AddFriend;
        [SerializeField] private Button btn_CancelRequest;

        [Header("Data")]
        public PlayerSearchResultDto Data { get; private set; }
        public PlayerItemMode Mode { get; private set; }

        public Button Btn_Avatar => btn_Avatar;
        public Button Btn_JoinLobby => btn_JoinLobby;
        public Button Btn_Invite => btn_Invite;
        public Button Btn_AddFriend => btn_AddFriend;
        public Button Btn_CancelRequest => btn_CancelRequest;

        /// <summary>Cập nhật trạng thái "đã gửi lời mời" tại chỗ (ẩn nút +, hiện Pending + nút hủy).</summary>
        public void SetRequestSent(bool sent)
        {
            if (Data == null) return;
            if (string.Equals(Data.Relationship, FriendRelationshipNames.Friend, System.StringComparison.OrdinalIgnoreCase)) return;
            Data.Relationship = sent ? FriendRelationshipNames.RequestSent : FriendRelationshipNames.Stranger;
            UpdateModeUI();
        }

        public void Bind(PlayerSearchResultDto data, PlayerItemMode mode)
        {
            Data = data;
            Mode = mode;

            if (txt_PlayerName != null)
                txt_PlayerName.text = data.FullName;

            // Chưa kết bạn thì không hiện trạng thái online/offline (backend cũng trả "Hidden").
            bool friendLike = mode != PlayerItemMode.Other ||
                              string.Equals(data.Relationship, FriendRelationshipNames.Friend, System.StringComparison.OrdinalIgnoreCase);
            if (txt_Status != null) txt_Status.gameObject.SetActive(friendLike);
            if (txt_Status != null && friendLike)
            {
                txt_Status.text = data.ParsedStatus == OnlineStatus.InLobby ? "In Lobby" : data.ParsedStatus.ToString();
                switch (data.ParsedStatus)
                {
                    case OnlineStatus.Online:
                        txt_Status.color = new Color(0.22f, 0.58f, 0.14f); break;
                    case OnlineStatus.Offline:
                        txt_Status.color = new Color(0.55f, 0.5f, 0.45f); break;
                    case OnlineStatus.InLobby:
                        txt_Status.color = new Color(0.55f, 0.3f, 0.75f); break;
                    case OnlineStatus.InGame:
                        txt_Status.color = new Color(0.2f, 0.4f, 0.85f); break;
                    default:
                        txt_Status.color = new Color(0.36f, 0.22f, 0.11f);
                        break;
                }
            }

            UpdateModeUI();
        }

        public void RefreshContext() => UpdateModeUI();

        private void UpdateModeUI()
        {
            bool showRelationship = Mode == PlayerItemMode.Other;
            if (buttonGroup != null) buttonGroup.SetActive(!showRelationship);
            bool isFriend = Data != null &&
                            string.Equals(Data.Relationship, FriendRelationshipNames.Friend, System.StringComparison.OrdinalIgnoreCase);
            bool requestSent = Data != null && !isFriend &&
                               (string.Equals(Data.Relationship, FriendRelationshipNames.RequestSent, System.StringComparison.OrdinalIgnoreCase) ||
                                FriendRequestData.Instance != null && FriendRequestData.Instance.IsRequestSent(Data.UserId));
            // Tab Add Friend: người đã là bạn không cần nhãn; người lạ có nút +; đã gửi thì hiện Pending + nút hủy.
            if (relationshipGroup != null) relationshipGroup.SetActive(showRelationship && !isFriend);
            if (btn_AddFriend != null) btn_AddFriend.gameObject.SetActive(showRelationship && !isFriend && !requestSent);
            if (btn_CancelRequest != null) btn_CancelRequest.gameObject.SetActive(showRelationship && requestSent);
            if (relationshipText != null)
            {
                relationshipText.gameObject.SetActive(showRelationship && requestSent);
                relationshipText.text = "Pending";
                relationshipText.color = new Color(0.36f, 0.22f, 0.11f);
            }
            // Reset all buttons
            if (btn_JoinLobby != null) btn_JoinLobby.gameObject.SetActive(false);
            if (btn_Invite != null) btn_Invite.gameObject.SetActive(false);

            switch (Mode)
            {
                case PlayerItemMode.Friend:
                    if (btn_JoinLobby != null) 
                    {
                        bool canJoin = Data != null && Data.ParsedStatus == OnlineStatus.InLobby &&
                                       !string.Equals(Data.CurrentRoomId, LobbyData.Instance.LobbyCode,
                                           System.StringComparison.OrdinalIgnoreCase);
                        btn_JoinLobby.gameObject.SetActive(canJoin);
                    }
                    if (btn_Invite != null)
                    {
                        bool inLobby = !string.IsNullOrEmpty(LobbyData.Instance.LobbyCode);
                        bool available = Data != null &&
                                         (Data.ParsedStatus == OnlineStatus.Online || Data.ParsedStatus == OnlineStatus.InLobby);
                        // Trạng thái phòng từ server có thể trễ: kiểm tra thêm danh sách người chơi thật của lobby.
                        bool alreadyHere = Data != null &&
                                           (string.Equals(Data.CurrentRoomId, LobbyData.Instance.LobbyCode,
                                                System.StringComparison.OrdinalIgnoreCase) ||
                                            PanicKitchen.Menu.Core.LobbyNetworkManager.IsMember(Data.UserId));
                        btn_Invite.gameObject.SetActive(inLobby && available && !alreadyHere);
                    }
                    break;
                case PlayerItemMode.Invite:
                    if (btn_Invite != null)
                        btn_Invite.gameObject.SetActive(Data == null || !PanicKitchen.Menu.Core.LobbyNetworkManager.IsMember(Data.UserId));
                    break;
            }
        }
    }
}
