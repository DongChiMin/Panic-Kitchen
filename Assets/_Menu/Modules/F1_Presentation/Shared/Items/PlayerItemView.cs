using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using System;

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
        [SerializeField] private Button btn_Info;
        // Action
        [SerializeField] private Button btn_AddFriend;
        [SerializeField] private Button btn_UnFriend;
        [SerializeField] private Button btn_Invite;

        [Header("Data")]
        public PlayerSearchResultDto Data { get; private set; }
        public PlayerItemMode Mode { get; private set; }

        public Button Btn_Info => btn_Info;
        public Button Btn_JoinLobby => btn_JoinLobby;
        public Button Btn_AddFriend => btn_AddFriend;
        public Button Btn_UnFriend => btn_UnFriend;
        public Button Btn_Invite => btn_Invite;

        public void Bind(PlayerSearchResultDto data, PlayerItemMode mode)
        {
            Data = data;
            Mode = mode;

            if (txt_PlayerName != null)
                txt_PlayerName.text = data.FullName;

            if (txt_Status != null)
            {
                txt_Status.text = data.Status;
                switch (data.Status)
                {
                    case "Online": 
                        txt_Status.color = Color.green; break;
                    case "Offline":
                        txt_Status.color = Color.red; break;
                    case "In Lobby":
                    case "InLobby":
                        txt_Status.color = Color.purple; break;
                    case "Playing":
                    case "InGame":
                        txt_Status.color = Color.blue; break;
                    default:
                        txt_Status.color = Color.white;
                        break;
                }
            }

            UpdateModeUI();
        }

        private void UpdateModeUI()
        {
            // Reset all buttons
            if (btn_JoinLobby != null) btn_JoinLobby.gameObject.SetActive(false);
            if (btn_AddFriend != null) btn_AddFriend.gameObject.SetActive(false);
            if (btn_UnFriend != null) btn_UnFriend.gameObject.SetActive(false);
            if (btn_Invite != null) btn_Invite.gameObject.SetActive(false);

            // btn_Info is active in all modes
            if (btn_Info != null) btn_Info.gameObject.SetActive(true);

            switch (Mode)
            {
                case PlayerItemMode.Friend:
                    if (btn_UnFriend != null) btn_UnFriend.gameObject.SetActive(true);
                    if (btn_JoinLobby != null) 
                    {
                        bool canJoin = Data != null && (Data.Status == "In Lobby" || Data.Status == "InLobby");
                        btn_JoinLobby.gameObject.SetActive(canJoin);
                    }
                    break;
                case PlayerItemMode.Other:
                    if (btn_AddFriend != null) btn_AddFriend.gameObject.SetActive(true);
                    break;
                case PlayerItemMode.Invite:
                    if (btn_Invite != null) btn_Invite.gameObject.SetActive(true);
                    break;
            }
        }
    }
}
