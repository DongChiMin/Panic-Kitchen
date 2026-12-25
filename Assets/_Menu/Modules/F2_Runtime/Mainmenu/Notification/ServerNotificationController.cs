using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Runtime
{
    [DefaultExecutionOrder(-1000)]
    public class ServerNotificationController : MonoBehaviour
    {
        private static ServerNotificationController _instance;
        [SerializeField] private ServerNotificationView view;
        [SerializeField] private MenuPanelEvent panelEvent;
        private ServerNotificationDto _current;
        private bool _closing;
        private bool _retrying;
        private bool _handlingHostLoss;
        private bool _handlingKick;
        private ServerNotificationData _notificationData;
        private LobbyResponseDto _recoveryLobby;
        private int _recoveryVersion;
        private System.Threading.Tasks.TaskCompletionSource<bool> _accountRestoreDecision;

        public static async System.Threading.Tasks.Task<bool> OfferAccountRestoreAsync()
        {
            for (var i = 0; i < 50 && _instance == null; i++)
                await System.Threading.Tasks.Task.Delay(100);
            if (_instance == null || _instance._accountRestoreDecision != null) return false;
            var controller = _instance;
            var decision = new System.Threading.Tasks.TaskCompletionSource<bool>();
            controller._accountRestoreDecision = decision;
            ServerNotificationData.Instance.Add(new ServerNotificationDto
            {
                Title = ServerNotificationTitle.RestoreAccount,
                Body = "Your account is deactivated and scheduled for deletion. Would you like to restore it?"
            });
            return await decision.Task;
        }

        public static async System.Threading.Tasks.Task OfferLobbyRecoveryAsync(LobbyResponseDto lobby)
        {
            if (lobby == null) return;
            for (var i = 0; i < 50 && _instance == null; i++)
                await System.Threading.Tasks.Task.Delay(100);
            if (_instance == null) return;
            var controller = _instance;
            var isHost = false;
            if (lobby.Members != null)
                foreach (var member in lobby.Members)
                    if (member.UserId == UserSession.UserId) isHost = member.IsHost;
            if (lobby.Status != "Pending" || isHost)
            {
                await controller.CleanupRecoveredLobbyAsync(lobby);
                ServerNotificationData.Instance.Add(new ServerNotificationDto
                {
                    Title = ServerNotificationTitle.LobbyRecoveryUnavailable,
                    Body = isHost
                        ? "The previous host session cannot be restored. The lobby has been closed."
                        : "Gameplay cannot be restored safely. Your previous lobby membership was removed."
                });
                return;
            }
            controller._recoveryLobby = lobby;
            var hostName = "Unknown";
            if (lobby.Members != null)
                foreach (var member in lobby.Members)
                    if (member.IsHost) hostName = member.Username;
            ServerNotificationData.Instance.Add(new ServerNotificationDto
            {
                Title = ServerNotificationTitle.ResumeLobby,
                Body = $"Lobby {lobby.LobbyCode} | Host: {hostName} | {lobby.Members?.Length ?? 0}/{lobby.MaxPlayers} players | {lobby.Status} | Map: {(string.IsNullOrEmpty(lobby.SelectedMap) ? "Not selected" : lobby.SelectedMap)}. Press OK to continue or Exit to stay in the menu."
            });
            var version = ++controller._recoveryVersion;
            await System.Threading.Tasks.Task.Delay(System.TimeSpan.FromSeconds(60));
            if (controller != null && version == controller._recoveryVersion && controller._recoveryLobby == lobby)
                await controller.DeclineRecoveryAsync();
        }

        private async System.Threading.Tasks.Task CleanupRecoveredLobbyAsync(LobbyResponseDto lobby)
        {
            try { await LobbyApiClient.LeaveLobbyAsync(lobby.LobbyCode); }
            catch (System.Exception ex) { Debug.LogWarning($"[ServerNotificationController] Recovery cleanup failed: {ex.Message}"); }
        }

        private async System.Threading.Tasks.Task DeclineRecoveryAsync()
        {
            int session = DongChiMin.Shared.PlaySession.Id;
            var lobby = _recoveryLobby;
            _recoveryLobby = null;
            _recoveryVersion++;
            if (lobby != null) await CleanupRecoveredLobbyAsync(lobby);
            if (IsStale(session)) return;
            if (_current?.Title == ServerNotificationTitle.ResumeLobby) DismissCurrent();
        }

        private async System.Threading.Tasks.Task AcceptRecoveryAsync()
        {
            int session = DongChiMin.Shared.PlaySession.Id;
            var lobby = _recoveryLobby;
            if (lobby == null) return;
            _recoveryLobby = null;
            _recoveryVersion++;
            _retrying = true;
            SetButtonsInteractable(false);
            view?.Bind(new ServerNotificationDto { Title = ServerNotificationTitle.ResumeLobby, Body = "Connecting to the lobby..." });
            var connected = false;
            try
            {
                var current = await LobbyApiClient.GetLobbyAsync(lobby.LobbyCode);
                if (current == null || current.Status != "Pending" || current.Members == null ||
                    System.Array.Find(current.Members, m => m.UserId == UserSession.UserId) == null)
                    throw new System.InvalidOperationException("The lobby is no longer available.");
                var completion = new System.Threading.Tasks.TaskCompletionSource<bool>();
                var started = await LobbyManager.JoinLobbyAsync(lobby.LobbyCode, (success, _) => completion.TrySetResult(success));
                if (started)
                {
                    var winner = await System.Threading.Tasks.Task.WhenAny(completion.Task, System.Threading.Tasks.Task.Delay(20000));
                    connected = winner == completion.Task && await completion.Task;
                    if (connected) await LobbyApiClient.ConfirmRecoveryAsync(lobby.LobbyCode);
                }
            }
            catch (System.Exception ex) { Debug.LogWarning($"[ServerNotificationController] Recovery failed: {ex.Message}"); }
            finally
            {
                if (!IsStale(session))
                {
                    _retrying = false;
                    SetButtonsInteractable(true);
                }
            }
            if (IsStale(session)) return;
            if (!connected)
            {
                LobbyNetworkManager.Instance?.Shutdown();
                LobbyData.Instance?.Clear();
                await CleanupRecoveredLobbyAsync(lobby);
                if (IsStale(session)) return;
                ServerNotificationData.Instance.Add(new ServerNotificationDto { Title = ServerNotificationTitle.FailedToJoinLobby, Body = "Could not reconnect to the lobby. Your old membership was removed." });
            }
            DismissCurrent();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreatePersistentOverlay()
        {
            var prefab = Resources.Load<GameObject>("ServerNotificationPanel");
            if (prefab == null)
            {
                Debug.LogError("ServerNotificationPanel prefab is missing from Resources.");
                return;
            }

            var canvasObject = new GameObject("PersistentNotificationCanvas", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1000;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            Object.DontDestroyOnLoad(canvasObject);
            Object.Instantiate(prefab, canvasObject.transform, false);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        private void OnEnable()
        {
            if (_instance != this) return;
            if (view != null)
            {
                view.CloseButton?.onClick.AddListener(Close);
                view.OkButton?.onClick.AddListener(Ok);
            }
            _notificationData = ServerNotificationData.Instance;
            if (_notificationData != null)
            {
                _notificationData.OnNotificationReceived += HandleNotification;
                _notificationData.OnConnectionRecovered += HandleConnectionRecovered;
            }
            LobbyNetworkManager.Instance.OnDisconnected += HandleHostDisconnected;
        }

        private void Start()
        {
            if (_instance != this) return;
            ShowNext();
        }

        private void OnDisable()
        {
            if (_instance != this) return;
            if (view != null)
            {
                view.CloseButton?.onClick.RemoveListener(Close);
                view.OkButton?.onClick.RemoveListener(Ok);
            }
            if (_notificationData != null)
            {
                _notificationData.OnNotificationReceived -= HandleNotification;
                _notificationData.OnConnectionRecovered -= HandleConnectionRecovered;
            }
            _notificationData = null;
            if (LobbyNetworkManager.Instance != null)
                LobbyNetworkManager.Instance.OnDisconnected -= HandleHostDisconnected;
        }

        private void OnDestroy()
        {
            _accountRestoreDecision?.TrySetResult(false);
            _accountRestoreDecision = null;
            if (_instance == this) _instance = null;
        }

        private void HandleHostDisconnected()
        {
            var lobby = LobbyData.Instance;
            if (lobby == null || string.IsNullOrEmpty(lobby.LobbyCode) ||
                LobbyManager.Instance != null && LobbyManager.Instance.IsConnecting) return;
            if (lobby.IsHost)
            {
                // Host chỉ nhận sự kiện này khi transport hỏng (mất Relay): Netcode đã tự tắt, ở lại là phòng chết không ai vào được.
                if (!_handlingHostLoss)
                    DongChiMin.Shared.ToastData.Error("Lost connection to the relay server. The room has been closed.");
            }
            else ServerNotificationData.Instance.ReportHostDisconnected();

            if (_handlingHostLoss) return;
            _handlingHostLoss = true;
            _ = ReturnFromLostGameAsync();
        }

        private async System.Threading.Tasks.Task ReturnFromLostGameAsync()
        {
            int session = DongChiMin.Shared.PlaySession.Id;
            try { await LobbyManager.LeaveLobbyAsync(); }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"[ServerNotificationController] Could not leave disconnected lobby: {exception.Message}");
            }
            finally
            {
                // Phiên đã đổi (Stop → Play lại): không được load scene của phiên mới.
                if (!IsStale(session))
                {
                    if (Application.isPlaying && SceneManager.GetActiveScene().name != "MainMenu_Scene")
                        SceneManager.LoadScene("MainMenu_Scene");
                    _handlingHostLoss = false;
                }
            }
        }

        private void HandleNotification(ServerNotificationDto notification)
        {
            if (notification.Title == ServerNotificationTitle.KickedFromLobby && !_handlingKick)
            {
                _handlingKick = true;
                _ = ReturnFromKickedLobbyAsync();
            }

            if (_current != null || _closing) return;
            ShowNext();
        }

        private void HandleConnectionRecovered()
        {
            if (_current != null && IsConnectionError(_current.Title)) DismissCurrent();
        }

        private async System.Threading.Tasks.Task ReturnFromKickedLobbyAsync()
        {
            int session = DongChiMin.Shared.PlaySession.Id;
            try
            {
                // LeaveLobbyAsync shuts down Netcode, clears LobbyData, and restores presence.
                await LobbyManager.LeaveLobbyAsync();
            }
            catch (System.Exception exception)
            {
                if (IsStale(session)) return;
                Debug.LogWarning($"[ServerNotificationController] Could not leave kicked lobby: {exception.Message}");
                LobbyNetworkManager.Instance?.Shutdown();
                LobbyData.Instance?.Clear();
            }
            finally
            {
                if (!IsStale(session))
                {
                    if (Application.isPlaying && SceneManager.GetActiveScene().name != "MainMenu_Scene")
                        SceneManager.LoadScene("MainMenu_Scene");
                    _handlingKick = false;
                }
            }
        }

        public void ShowNext()
        {
            if (_instance != this || !isActiveAndEnabled) return;
            if (_current != null || _closing || !ServerNotificationData.Instance.TryDequeue(out var notification)) return;
            _current = notification;
            view?.Bind(_current);
            panelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }

        public void Close()
        {
            if (_current == null || _closing || _retrying) return;
            if (_current.Title == ServerNotificationTitle.RestoreAccount)
            {
                var decision = _accountRestoreDecision;
                _accountRestoreDecision = null;
                DismissCurrent();
                decision?.TrySetResult(false);
                return;
            }
            if (_current.Title == ServerNotificationTitle.ResumeLobby) { _ = DeclineRecoveryAsync(); return; }
            if (IsConnectionError(_current.Title) && ServerNotificationData.Instance.HasConnectionFailure)
            {
                _ = RetryCurrentConnectionAsync(_current);
                return;
            }
            DismissCurrent();
        }

        private void Ok()
        {
            if (_current?.Title == ServerNotificationTitle.RestoreAccount && !_retrying)
            {
                var decision = _accountRestoreDecision;
                _accountRestoreDecision = null;
                DismissCurrent();
                decision?.TrySetResult(true);
            }
            else if (_current?.Title == ServerNotificationTitle.ResumeLobby && !_retrying)
                _ = AcceptRecoveryAsync();
            else Close();
        }

        // Domain Reload tắt: tác vụ async dang dở của phiên Play trước vẫn chạy tiếp sau khi Stop → phải tự dừng.
        private bool IsStale(int session) => this == null || DongChiMin.Shared.PlaySession.IsStale(session);

        private static bool IsConnectionError(ServerNotificationTitle title) =>
            title == ServerNotificationTitle.PresenceUnavailable ||
            title == ServerNotificationTitle.BackendUnreachable ||
            title == ServerNotificationTitle.BackendServerError;

        private async System.Threading.Tasks.Task RetryCurrentConnectionAsync(ServerNotificationDto notification)
        {
            int session = DongChiMin.Shared.PlaySession.Id;
            _retrying = true;
            SetButtonsInteractable(false);
            view?.Bind(new ServerNotificationDto { Title = notification.Title, Body = "Trying to reconnect..." });

            try
            {
                var state = ServerNotificationData.Instance;
                var restTask = state.HasRestFailure
                    ? ApiHttpClient.ProbeBackendAsync()
                    : System.Threading.Tasks.Task.FromResult(true);
                var presenceTask = state.HasPresenceFailure
                    ? MenuRealtimeData.Instance.RetryConnectionNowAsync()
                    : System.Threading.Tasks.Task.FromResult(true);
                await System.Threading.Tasks.Task.WhenAll(restTask, presenceTask);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"[ServerNotificationController] Reconnect attempt failed: {exception.Message}");
            }
            finally
            {
                if (!IsStale(session) && _current == notification)
                {
                    _retrying = false;
                    SetButtonsInteractable(true);
                }
            }

            if (IsStale(session) || _current != notification) return;
            var currentFailure = ServerNotificationData.Instance.CurrentConnectionFailure();
            if (currentFailure == null) DismissCurrent();
            else view?.Bind(currentFailure);
        }

        private void SetButtonsInteractable(bool interactable)
        {
            if (view == null) return;
            if (view.CloseButton != null) view.CloseButton.interactable = interactable;
            if (view.OkButton != null) view.OkButton.interactable = interactable;
        }

        private void DismissCurrent()
        {
            if (_current == null || _closing) return;
            _current = null;
            _retrying = false;
            SetButtonsInteractable(true);
            _closing = true;
            panelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () =>
            {
                _closing = false;
                ShowNext();
            }));
        }
    }
}
