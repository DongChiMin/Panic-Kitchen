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
            ServerNotificationTitle.PresenceUnavailable => "Real-time Connection Lost",
            ServerNotificationTitle.BackendUnreachable => "Unable to Connect to Server",
            ServerNotificationTitle.BackendServerError => "Server Error",
            ServerNotificationTitle.BackendConnectionRestored => "Connection Restored",
            ServerNotificationTitle.GameHostDisconnected => "Disconnected from Host",
            _ => value.ToString()
        };
    }
}
