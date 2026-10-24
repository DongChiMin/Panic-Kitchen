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
                view.OkButton?.onClick.AddListener(Close);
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
                view.OkButton?.onClick.RemoveListener(Close);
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
            if (_instance == this) _instance = null;
        }

        private void HandleHostDisconnected()
        {
            var lobby = LobbyData.Instance;
            if (lobby == null || string.IsNullOrEmpty(lobby.LobbyCode) || lobby.IsHost ||
                LobbyManager.Instance != null && LobbyManager.Instance.IsConnecting) return;
            ServerNotificationData.Instance.ReportHostDisconnected();

            if (_handlingHostLoss) return;
            _handlingHostLoss = true;
            _ = ReturnFromLostGameAsync();
        }

        private async System.Threading.Tasks.Task ReturnFromLostGameAsync()
        {
            try { await LobbyManager.LeaveLobbyAsync(); }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"[ServerNotificationController] Could not leave disconnected lobby: {exception.Message}");
            }
            finally
            {
                if (Application.isPlaying && SceneManager.GetActiveScene().name != "MainMenu_Scene")
                    SceneManager.LoadScene("MainMenu_Scene");
                _handlingHostLoss = false;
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
            try
            {
                // LeaveLobbyAsync shuts down Netcode, clears LobbyData, and restores presence.
                await LobbyManager.LeaveLobbyAsync();
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"[ServerNotificationController] Could not leave kicked lobby: {exception.Message}");
                LobbyNetworkManager.Instance?.Shutdown();
                LobbyData.Instance?.Clear();
            }
            finally
            {
                if (Application.isPlaying && SceneManager.GetActiveScene().name != "MainMenu_Scene")
                    SceneManager.LoadScene("MainMenu_Scene");
                _handlingKick = false;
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
            if (IsConnectionError(_current.Title) && ServerNotificationData.Instance.HasConnectionFailure)
            {
                _ = RetryCurrentConnectionAsync(_current);
                return;
            }
            DismissCurrent();
        }

        private static bool IsConnectionError(ServerNotificationTitle title) =>
            title == ServerNotificationTitle.PresenceUnavailable ||
            title == ServerNotificationTitle.BackendUnreachable ||
            title == ServerNotificationTitle.BackendServerError;

        private async System.Threading.Tasks.Task RetryCurrentConnectionAsync(ServerNotificationDto notification)
        {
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
                if (_current == notification)
                {
                    _retrying = false;
                    SetButtonsInteractable(true);
                }
            }

            if (_current != notification) return;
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
