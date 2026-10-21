using System;
using System.Collections.Generic;
using UnityEngine;
using PanicKitchen.Core;

namespace PanicKitchen.Menu.Data
{
    public enum ServerNotificationTitle
    {
        DecliningInvitation,
        FailedToJoinLobby
    }

    [Serializable]
    public class ServerNotificationDto
    {
        public ServerNotificationTitle Title;
        public string Body = string.Empty;

        public void Normalize()
        {
        }
    }

    public class ServerNotificationData : Singleton<ServerNotificationData>
    {
        private readonly List<ServerNotificationDto> _notifications = new();

        public IReadOnlyList<ServerNotificationDto> Notifications => _notifications;
        public event Action<ServerNotificationDto> OnNotificationAdded;

        public void Add(ServerNotificationDto notification)
        {
            if (notification == null) return;
            _notifications.Add(notification);
            OnNotificationAdded?.Invoke(notification);
        }
    }
}
