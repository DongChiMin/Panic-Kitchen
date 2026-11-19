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
        private Canvas _canvas;
        private CanvasGroup _group;
        private RectTransform _bar;
        private NetworkSceneManager _sceneManager;
        private bool _waiting;
        private bool _loaded;
        private bool _revealing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            var root = new GameObject("PersistentGameplayLoading", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(CanvasGroup), typeof(GraphicRaycaster));
            root.AddComponent<GameplayLoadingScreen>();
        }

        private void Awake()
        {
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
            labelRect.sizeDelta = new Vector2(500f, 70f);
            labelRect.anchoredPosition = new Vector2(0f, 20f);
            var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = "Loading...";
            label.fontSize = 36f;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;

            var track = CreateRect("Track", transform);
            track.sizeDelta = new Vector2(240f, 5f);
            track.anchoredPosition = new Vector2(0f, -40f);
            track.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            _bar = CreateRect("Motion", track);
            _bar.sizeDelta = new Vector2(60f, 5f);
            _bar.gameObject.AddComponent<Image>().color = new Color(1f, 0.72f, 0.36f);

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
                ShowLoading();
                _loaded = true;
            }
        }

        private void HandleNetworkSceneEvent(SceneEvent sceneEvent)
        {
            if (sceneEvent.SceneEventType != SceneEventType.Load || sceneEvent.SceneName != GameplayScene ||
                sceneEvent.ClientId != NetworkManager.Singleton.LocalClientId) return;
            ShowLoading();
            _loaded = false;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == GameplayScene && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                // Fallback cho mở Gameplay trực tiếp hoặc StartHost + LoadScene trong cùng frame.
                ShowLoading();
                _loaded = true;
            }
            else
            {
                _waiting = _revealing = false;
                _canvas.enabled = false;
            }
        }

        private void ShowLoading()
        {
            _waiting = true;
            _revealing = false;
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
            if (_waiting && _loaded && connection != null && connection.IsSpawned &&
                connection.gameObject.scene == SceneManager.GetActiveScene() && connection.IsPresentationReady)
            {
                _waiting = false;
                _revealing = true;
            }

            if (!_revealing) return;
            _group.alpha = Mathf.MoveTowards(_group.alpha, 0f, Time.unscaledDeltaTime / 0.3f);
            if (_group.alpha > 0f) return;
            _group.blocksRaycasts = false;
            _canvas.enabled = false;
            _revealing = false;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_sceneManager != null) _sceneManager.OnSceneEvent -= HandleNetworkSceneEvent;
        }
    }
}
