using System;
using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    public enum ServerNotificationTitle
    {
        // Keep the first three values aligned with the server enum.
        DecliningInvitation = 0,
        FailedToJoinLobby = 1,
        KickedFromLobby = 2,
        PresenceUnavailable = 3,
        BackendUnreachable = 4,
        BackendServerError = 5,
        GameHostDisconnected = 7,
        SignedInElsewhere = 8,
        ResumeLobby = 9,
        LobbyRecoveryUnavailable = 10,
        RestoreAccount = 11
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
        private static bool _isQuitting;
        private readonly Queue<ServerNotificationDto> _pending = new();
        private bool _restUnavailable;
        private bool _restServerError;
        private bool _presenceUnavailable;
        private bool _backendIssueNotified;
        private bool _hostDisconnectNotified;
        public event Action<ServerNotificationDto> OnNotificationReceived;
        public event Action OnConnectionRecovered;
        public bool HasRestFailure => _restUnavailable;
        public bool HasPresenceFailure => _presenceUnavailable;
        public bool HasConnectionFailure => _restUnavailable || _presenceUnavailable;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => _isQuitting = false;

        private void OnApplicationQuit() => _isQuitting = true;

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
            if (_isQuitting || !Application.isPlaying) return null;
            if (Singleton<ServerNotificationData>.Instance != null) return Singleton<ServerNotificationData>.Instance;
            var existing = FindAnyObjectByType<ServerNotificationData>(FindObjectsInactive.Include);
            if (existing != null) return existing;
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
            RemoveQueuedConnectionFailures();
            OnConnectionRecovered?.Invoke();
        }

        private void RemoveQueuedConnectionFailures()
        {
            var count = _pending.Count;
            for (var i = 0; i < count; i++)
            {
                var notification = _pending.Dequeue();
                if (notification.Title != ServerNotificationTitle.PresenceUnavailable &&
                    notification.Title != ServerNotificationTitle.BackendUnreachable &&
                    notification.Title != ServerNotificationTitle.BackendServerError)
                    _pending.Enqueue(notification);
            }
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
                    notification.Title != ServerNotificationTitle.BackendServerError)
                    _pending.Enqueue(notification);
            }
        }

        public bool TryDequeue(out ServerNotificationDto notification) => _pending.TryDequeue(out notification);
    }
}
