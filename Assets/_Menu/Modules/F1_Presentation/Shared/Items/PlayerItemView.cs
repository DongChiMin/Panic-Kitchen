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

        [Header("Data")]
        public PlayerSearchResultDto Data { get; private set; }
        public PlayerItemMode Mode { get; private set; }

        public Button Btn_Avatar => btn_Avatar;
        public Button Btn_JoinLobby => btn_JoinLobby;
        public Button Btn_Invite => btn_Invite;

        public void Bind(PlayerSearchResultDto data, PlayerItemMode mode)
        {
            Data = data;
            Mode = mode;

            if (txt_PlayerName != null)
                txt_PlayerName.text = data.FullName;

            if (txt_Status != null)
            {
                txt_Status.text = data.ParsedStatus == OnlineStatus.InLobby ? "In Lobby" : data.ParsedStatus.ToString();
                switch (data.ParsedStatus)
                {
                    case OnlineStatus.Online:
                        txt_Status.color = Color.green; break;
                    case OnlineStatus.Offline:
                        txt_Status.color = Color.red; break;
                    case OnlineStatus.InLobby:
                        txt_Status.color = Color.purple; break;
                    case OnlineStatus.InGame:
                        txt_Status.color = Color.blue; break;
                    default:
                        txt_Status.color = Color.white;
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
            if (relationshipGroup != null) relationshipGroup.SetActive(showRelationship);
            if (relationshipText != null && Data != null)
                if (string.Equals(Data.Relationship, "Friend", System.StringComparison.OrdinalIgnoreCase))
                {
                    relationshipText.text = "Friended";
                    relationshipText.color = Color.green;
                }
                else
                {
                    relationshipText.text = "Stranger";
                    relationshipText.color = Color.red;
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
                        bool alreadyHere = Data != null &&
                                           string.Equals(Data.CurrentRoomId, LobbyData.Instance.LobbyCode,
                                               System.StringComparison.OrdinalIgnoreCase);
                        btn_Invite.gameObject.SetActive(inLobby && available && !alreadyHere);
                    }
                    break;
                case PlayerItemMode.Invite:
                    if (btn_Invite != null) btn_Invite.gameObject.SetActive(true);
                    break;
            }
        }
    }
}
