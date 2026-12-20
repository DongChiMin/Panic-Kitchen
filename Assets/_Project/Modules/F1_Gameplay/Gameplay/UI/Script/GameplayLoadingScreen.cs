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
        private const string PrefabPath = "GameplayLoadingScreen";
        // Giống phase Loading của intro: giữ tối thiểu để màn load không chớp nhoáng rồi vào luôn.
        private const float MinShowSeconds = 2.5f;
        private const float FadeInSeconds = 0.22f;
        private const float FadeOutSeconds = 0.32f;
        private float _opacity;

        [Header("Bố cục từ prefab Resources/GameplayLoadingScreen (cùng format intro ở Bootstrap_Scene)")]
        [SerializeField] private RectTransform _spinner;
        [SerializeField] private float _spinnerSpeed = 270f;
        [SerializeField] private GameObject _indicator;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private TMP_Text _recoveryLabel;
        [SerializeField] private Button _recovery;
        private Canvas _canvas;
        private CanvasGroup _group;
        private float _minUntil;
        private bool _revealPending;
        private NetworkSceneManager _sceneManager;
        private string _destination;
        private float _deadline;
        private bool _waiting;
        private bool _loaded;
        private bool _revealing;

        public static void BeginMenuLoading(string message) => _instance?.ShowLoading(MainMenuScene, message);

        /// <summary>Hiện màn loading ngay lúc bấm Start (trước khi scene load) để không có màn trung gian khác nháy lên.</summary>
        public static void BeginGameplayLoading() => _instance?.ShowLoading(GameplayScene, "Loading level…");

        /// <summary>
        /// Chờ màn đen che kín (fade-in xong) trước khi đổi scene, để scene mới / lobby không lộ trong lúc đang mờ vào.
        /// Trả về ngay nếu không có màn loading đang hiện; có trần thời gian nên không bao giờ kẹt.
        /// </summary>
        public static async System.Threading.Tasks.Task WhenCoveredAsync()
        {
            float until = Time.unscaledTime + 1f;
            while (_instance != null && _instance._canvas.enabled && !_instance._revealing
                   && _instance._opacity < 1f && Time.unscaledTime < until)
                await System.Threading.Tasks.Task.Yield();
        }

        /// <summary>Host: che đen rồi chờ kín trước khi gọi đổi scene sang Gameplay (Retry / Next Level).</summary>
        public static System.Threading.Tasks.Task CoverForGameplayAsync()
        {
            BeginGameplayLoading();
            return WhenCoveredAsync();
        }

        /// <summary>Host: che đen rồi chờ kín trước khi đổi scene về MainMenu (Return to Lobby).</summary>
        public static System.Threading.Tasks.Task CoverForMenuAsync(string message)
        {
            BeginMenuLoading(message);
            return WhenCoveredAsync();
        }

        /// <summary>Bỏ màn che đã mở trước khi đổi scene mà việc đổi scene lại thất bại (scene chưa load).</summary>
        public static void CancelCover()
        {
            if (_instance != null && !_instance._loaded) _instance.BeginFadeOut();
        }

        /// <summary>Hủy màn loading đã mở bởi BeginGameplayLoading khi bắt đầu ván thất bại (scene chưa load).</summary>
        public static void CancelGameplayLoading()
        {
            if (_instance != null && _instance._destination == GameplayScene && !_instance._loaded)
                _instance.BeginFadeOut();
        }

        public static void FinishMenuLoading()
        {
            if (_instance != null && _instance._destination == MainMenuScene)
                _instance.Reveal();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            var prefab = Resources.Load<GameplayLoadingScreen>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("GameplayLoadingScreen prefab is missing from Resources (menu PanicKitchen/UI/Build Gameplay Loading Prefab).");
                return;
            }
            Instantiate(prefab).name = "PersistentGameplayLoading";
        }

        private void Awake()
        {
            _instance = this;
            SceneCover.Begin = (toGameplay, message) => toGameplay ? CoverForGameplayAsync() : CoverForMenuAsync(message);
            SceneCover.Cancel = CancelCover;
            DontDestroyOnLoad(gameObject);
            _canvas = GetComponent<Canvas>();
            _group = GetComponent<CanvasGroup>();
            _recovery.onClick.AddListener(RecoverFromTimeout);
            _recovery.gameObject.SetActive(false);
            _canvas.enabled = false;
            SceneManager.sceneLoaded += HandleSceneLoaded;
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
            _revealPending = false;
            _minUntil = Time.unscaledTime + MinShowSeconds;
            _label.text = message;
            _indicator.SetActive(true);
            _recovery.gameObject.SetActive(false);
            _group.alpha = Mathf.SmoothStep(0f, 1f, _opacity);
            _group.blocksRaycasts = true;
            _canvas.enabled = true;
        }

        private void Update()
        {
            BindSceneEvents();
            if (!_canvas.enabled) return;
            _spinner.Rotate(0f, 0f, -_spinnerSpeed * Time.unscaledDeltaTime);

            // Reveal đã được yêu cầu nhưng chưa đủ thời gian tối thiểu → chờ rồi mới mờ dần.
            if (_revealPending && Time.unscaledTime >= _minUntil)
                BeginFadeOut();

            float duration = _revealing ? FadeOutSeconds : FadeInSeconds;
            _opacity = Mathf.MoveTowards(_opacity, _revealing ? 0f : 1f, Time.unscaledDeltaTime / duration);
            _group.alpha = Mathf.SmoothStep(0f, 1f, _opacity);
            if (_revealing)
            {
                if (_opacity <= 0f) Hide();
                return;
            }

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
                    _indicator.SetActive(false);
                    _recoveryLabel.text = CanReturnToLobby() ? "Return to Lobby" : "Leave Game";
                    _recovery.gameObject.SetActive(true);
                }
            }

        }

        private void Reveal()
        {
            _waiting = false;
            _revealPending = true;
            _recovery.gameObject.SetActive(false);
        }

        private void BeginFadeOut()
        {
            _waiting = _revealPending = false;
            _revealing = true;
        }

        private void Hide()
        {
            _opacity = _group.alpha = 0f;
            _destination = null;
            _waiting = _loaded = _revealing = _revealPending = false;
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
            if (_instance == this)
            {
                _instance = null;
                SceneCover.Begin = null;
                SceneCover.Cancel = null;
            }
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_sceneManager != null) _sceneManager.OnSceneEvent -= HandleNetworkSceneEvent;
        }
    }
}
