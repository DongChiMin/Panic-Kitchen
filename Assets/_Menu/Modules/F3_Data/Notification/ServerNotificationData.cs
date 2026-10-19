using System;
using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    public enum ServerNotificationTitle
    {
        // Values 0 and 1 are sent by the backend. Keep them stable on the wire.
        DecliningInvitation = 0,
        FailedToJoinLobby = 1,
        PresenceUnavailable = 2,
        BackendUnreachable = 3,
        BackendServerError = 4,
        BackendConnectionRestored = 5,
        GameHostDisconnected = 6
    }

    [Serializable]
    public class ServerNotificationDto
    {
        public ServerNotificationTitle Title;
        public string Body;

        [SerializeField] private ServerNotificationTitle title;
        [SerializeField] private string body;

        public void Normalize()
        {
            if (string.IsNullOrEmpty(Body)) Body = body;
        }
    }

    public class ServerNotificationData : Singleton<ServerNotificationData>
    {
        private readonly Queue<ServerNotificationDto> _pending = new();
        private bool _restUnavailable;
        private bool _restServerError;
        private bool _presenceUnavailable;
        private bool _backendIssueNotified;
        private bool _hostDisconnectNotified;
        public event Action<ServerNotificationDto> OnNotificationReceived;
        public bool HasRestFailure => _restUnavailable;
        public bool HasPresenceFailure => _presenceUnavailable;
        public bool HasConnectionFailure => _restUnavailable || _presenceUnavailable;

        protected override void Awake()
        {
            base.Awake();
            if (Singleton<ServerNotificationData>.Instance == this)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
                MenuRealtimeData.EnsureInstance();
            }
        }

        public static ServerNotificationData EnsureInstance()
        {
            if (Singleton<ServerNotificationData>.Instance != null) return Singleton<ServerNotificationData>.Instance;
            var existing = FindAnyObjectByType<ServerNotificationData>(FindObjectsInactive.Include);
            if (existing != null) return existing;
            if (!Application.isPlaying) return null;
            return new GameObject(nameof(ServerNotificationData)).AddComponent<ServerNotificationData>();
        }

        public new static ServerNotificationData Instance => EnsureInstance();

        public void Add(ServerNotificationDto notification)
        {
            if (notification == null) return;
            notification.Normalize();
            _pending.Enqueue(notification);
            OnNotificationReceived?.Invoke(notification);
        }

        public void ReportRestFailure(bool serverError)
        {
            _restUnavailable = true;
            _restServerError = serverError;
            if (_backendIssueNotified) return;
            _backendIssueNotified = true;
            Add(CurrentConnectionFailure());
        }

        public void ReportRestRecovered()
        {
            _restUnavailable = false;
            _restServerError = false;
            ReportRecoveryIfReady();
        }

        public void ReportPresenceFailure()
        {
            _presenceUnavailable = true;
            if (_backendIssueNotified) return;
            _backendIssueNotified = true;
            Add(CurrentConnectionFailure());
        }

        public void ReportPresenceRecovered()
        {
            _presenceUnavailable = false;
            ReportRecoveryIfReady();
        }

        public ServerNotificationDto CurrentConnectionFailure()
        {
            if (_restUnavailable)
                return new ServerNotificationDto
                {
                    Title = _restServerError ? ServerNotificationTitle.BackendServerError : ServerNotificationTitle.BackendUnreachable,
                    Body = _restServerError
                        ? "Server is experiencing an issue. Please try again later."
                        : "Unable to connect to the server. Please check your internet connection and try again."
                };
            return _presenceUnavailable
                ? new ServerNotificationDto
                {
                    Title = ServerNotificationTitle.PresenceUnavailable,
                    Body = "Client is attempting to reconnect."
                }
                : null;
        }

        private void ReportRecoveryIfReady()
        {
            if (!_backendIssueNotified || _restUnavailable || _presenceUnavailable) return;
            _backendIssueNotified = false;
            Add(new ServerNotificationDto
            {
                Title = ServerNotificationTitle.BackendConnectionRestored,
                Body = "Connected to Server"
            });
        }

        public void ReportHostDisconnected()
        {
            if (_hostDisconnectNotified) return;
            _hostDisconnectNotified = true;
            Add(new ServerNotificationDto
            {
                Title = ServerNotificationTitle.GameHostDisconnected,
                Body = "Connection to the host was lost, or the game session has ended"
            });
        }

        public void ResetHostDisconnect() => _hostDisconnectNotified = false;

        public void ResetConnectionState()
        {
            _restUnavailable = false;
            _restServerError = false;
            _presenceUnavailable = false;
            _backendIssueNotified = false;
            var count = _pending.Count;
            for (var i = 0; i < count; i++)
            {
                var notification = _pending.Dequeue();
                if (notification.Title != ServerNotificationTitle.PresenceUnavailable &&
                    notification.Title != ServerNotificationTitle.BackendUnreachable &&
                    notification.Title != ServerNotificationTitle.BackendServerError &&
                    notification.Title != ServerNotificationTitle.BackendConnectionRestored)
                    _pending.Enqueue(notification);
            }
        }

        public bool TryDequeue(out ServerNotificationDto notification) => _pending.TryDequeue(out notification);
    }
}
