using DongChiMin.Shared;
using PanicKitchen.Network.Gameplay;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PanicKitchen.UI
{
    /// <summary>Màn che xuyên scene; chỉ mở gameplay sau khi mọi máy nhận đủ object của ván mới.</summary>
    public sealed class GameplayLoadingScreen : MonoBehaviour
    {
        private const string GameplayScene = "Gameplay";
        private const string MainMenuScene = "MainMenu_Scene";
        private const float LevelLoadTimeout = 45f;
        private static GameplayLoadingScreen _instance;
        private Canvas _canvas;
        private CanvasGroup _group;
        private RectTransform _bar;
        private TMP_Text _label;
        private TMP_Text _recoveryLabel;
        private Button _recovery;
        private NetworkSceneManager _sceneManager;
        private string _destination;
        private float _deadline;
        private bool _waiting;
        private bool _loaded;
        private bool _revealing;

        public static void BeginMenuLoading(string message) => _instance?.ShowLoading(MainMenuScene, message);

        public static void FinishMenuLoading()
        {
            if (_instance != null && _instance._destination == MainMenuScene)
                _instance.Reveal();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            var root = new GameObject("PersistentGameplayLoading", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(CanvasGroup), typeof(GraphicRaycaster));
            root.AddComponent<GameplayLoadingScreen>();
        }

        private void Awake()
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 32760;
            _group = GetComponent<CanvasGroup>();
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var background = CreateRect("Background", transform);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            background.gameObject.AddComponent<Image>().color = new Color(0.055f, 0.065f, 0.09f, 1f);

            var labelRect = CreateRect("Label", transform);
            labelRect.sizeDelta = new Vector2(900f, 70f);
            labelRect.anchoredPosition = new Vector2(0f, 20f);
            _label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            _label.fontSize = 36f;
            _label.alignment = TextAlignmentOptions.Center;
            _label.raycastTarget = false;

            var track = CreateRect("Track", transform);
            track.sizeDelta = new Vector2(240f, 5f);
            track.anchoredPosition = new Vector2(0f, -40f);
            track.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            _bar = CreateRect("Motion", track);
            _bar.sizeDelta = new Vector2(60f, 5f);
            _bar.gameObject.AddComponent<Image>().color = new Color(1f, 0.72f, 0.36f);

            var recoveryRect = CreateRect("Recovery", transform);
            recoveryRect.sizeDelta = new Vector2(320f, 70f);
            recoveryRect.anchoredPosition = new Vector2(0f, -75f);
            var buttonImage = recoveryRect.gameObject.AddComponent<Image>();
            buttonImage.color = new Color(0.22f, 0.26f, 0.34f);
            _recovery = recoveryRect.gameObject.AddComponent<Button>();
            _recovery.targetGraphic = buttonImage;
            _recovery.onClick.AddListener(RecoverFromTimeout);
            var recoveryText = CreateRect("Label", recoveryRect);
            recoveryText.anchorMin = Vector2.zero;
            recoveryText.anchorMax = Vector2.one;
            recoveryText.offsetMin = recoveryText.offsetMax = Vector2.zero;
            _recoveryLabel = recoveryText.gameObject.AddComponent<TextMeshProUGUI>();
            _recoveryLabel.fontSize = 28f;
            _recoveryLabel.alignment = TextAlignmentOptions.Center;
            _recoveryLabel.raycastTarget = false;
            _recovery.gameObject.SetActive(false);

            _canvas.enabled = false;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            return rect;
        }

        private void BindSceneEvents()
        {
            var network = NetworkManager.Singleton;
            var current = network != null && network.IsListening ? network.SceneManager : null;
            if (current == _sceneManager) return;
            if (_sceneManager != null) _sceneManager.OnSceneEvent -= HandleNetworkSceneEvent;
            _sceneManager = current;
            if (_sceneManager != null) _sceneManager.OnSceneEvent += HandleNetworkSceneEvent;
            // Luồng debug mở Gameplay trước rồi mới bấm Start Host: không che nút chọn role,
            // chỉ mở loading sau khi kết nối thực sự bắt đầu.
            if (_sceneManager != null && SceneManager.GetActiveScene().name == GameplayScene && !_waiting && !_revealing)
            {
                ShowLoading(GameplayScene, "Loading level…");
                _loaded = true;
            }
        }

        private void HandleNetworkSceneEvent(SceneEvent sceneEvent)
        {
            if (sceneEvent.SceneEventType != SceneEventType.Load ||
                sceneEvent.ClientId != NetworkManager.Singleton.LocalClientId) return;

            if (sceneEvent.SceneName == GameplayScene)
                ShowLoading(GameplayScene, "Loading level…");
            else if (sceneEvent.SceneName == MainMenuScene && SceneManager.GetActiveScene().name == GameplayScene)
                BeginMenuLoading("Returning to lobby…");
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == GameplayScene && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                // Fallback cho mở Gameplay trực tiếp hoặc StartHost + LoadScene trong cùng frame.
                if (!_waiting || _destination != GameplayScene)
                    ShowLoading(GameplayScene, "Loading level…");
                _loaded = true;
            }
            else if (scene.name != MainMenuScene || _destination != MainMenuScene)
            {
                Hide();
            }
        }

        private void ShowLoading(string destination, string message)
        {
            _destination = destination;
            _deadline = Time.unscaledTime + LevelLoadTimeout;
            _waiting = true;
            _loaded = false;
            _revealing = false;
            _label.text = message;
            _bar.parent.gameObject.SetActive(true);
            _recovery.gameObject.SetActive(false);
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
            _canvas.enabled = true;
        }

        private void Update()
        {
            BindSceneEvents();
            if (!_canvas.enabled) return;
            _bar.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 3f) * 90f, 0f);

            var connection = ConnectionController.Instance;
            if (_waiting && _destination == GameplayScene)
            {
                if (_loaded && connection != null && connection.IsSpawned &&
                    connection.gameObject.scene == SceneManager.GetActiveScene() && connection.IsPresentationReady)
                {
                    Reveal();
                }
                else if (Time.unscaledTime >= _deadline && !_recovery.gameObject.activeSelf)
                {
                    _label.text = "The level is taking too long to load.";
                    _bar.parent.gameObject.SetActive(false);
                    _recoveryLabel.text = CanReturnToLobby() ? "Return to Lobby" : "Leave Game";
                    _recovery.gameObject.SetActive(true);
                }
            }

            if (!_revealing) return;
            _group.alpha = Mathf.MoveTowards(_group.alpha, 0f, Time.unscaledDeltaTime / 0.3f);
            if (_group.alpha > 0f) return;
            Hide();
        }

        private void Reveal()
        {
            _waiting = false;
            _revealing = true;
            _recovery.gameObject.SetActive(false);
        }

        private void Hide()
        {
            _destination = null;
            _waiting = _loaded = _revealing = false;
            _group.blocksRaycasts = false;
            _canvas.enabled = false;
        }

        private static bool CanReturnToLobby()
        {
            var network = NetworkManager.Singleton;
            return network != null && network.IsHost && LevelSummaryButtonController.Instance != null
                && !string.IsNullOrEmpty(GameplaySessionData.Snapshot?.LobbyCode);
        }

        private void RecoverFromTimeout()
        {
            if (CanReturnToLobby() && LevelSummaryButtonController.Instance.TryReturnToLobby())
                return;

            GameSessionExit.Leave();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_sceneManager != null) _sceneManager.OnSceneEvent -= HandleNetworkSceneEvent;
        }
    }
}
