using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Presentation
{
    public class ServerNotificationView : BasePanel
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button okButton;

        public Button CloseButton => closeButton;
        public Button OkButton => okButton;

        public void Bind(ServerNotificationDto notification)
        {
            if (title != null) title.text = GetTitleText(notification.Title);
            if (body != null) body.text = notification.Body;
        }

        private static string GetTitleText(ServerNotificationTitle value) => value switch
        {
            ServerNotificationTitle.DecliningInvitation => "Declining invitation",
            ServerNotificationTitle.FailedToJoinLobby => "Failed to join lobby",
            ServerNotificationTitle.KickedFromLobby => "Kicked from lobby",
            ServerNotificationTitle.PresenceUnavailable => "Real-time Connection Lost",
            ServerNotificationTitle.BackendUnreachable => "Unable to Connect to Server",
            ServerNotificationTitle.BackendServerError => "Server Error",
            ServerNotificationTitle.GameHostDisconnected => "Disconnected from Host",
            ServerNotificationTitle.SignedInElsewhere => "Signed in on another device",
            ServerNotificationTitle.ResumeLobby => "Continue your lobby?",
            ServerNotificationTitle.LobbyRecoveryUnavailable => "Lobby recovery unavailable",
            ServerNotificationTitle.RestoreAccount => "Restore your account?",
            _ => value.ToString()
        };
    }
}
