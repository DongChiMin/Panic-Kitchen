using DongChiMin.Shared;
using PanicKitchen.Menu.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>
    /// Overlay toast tồn tại xuyên scene (tạo từ Resources/ToastPanel).
    /// Nhận yêu cầu từ <see cref="ToastData"/> và chuyển cho <see cref="ToastView"/>.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public sealed class ToastController : MonoBehaviour
    {
        private static ToastController _instance;
        [SerializeField] private ToastView view;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreatePersistentOverlay()
        {
            var prefab = Resources.Load<GameObject>("ToastPanel");
            if (prefab == null)
            {
                Debug.LogError("ToastPanel prefab is missing from Resources.");
                return;
            }

            var canvasObject = new GameObject("PersistentToastCanvas", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1100;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            DontDestroyOnLoad(canvasObject);
            Instantiate(prefab, canvasObject.transform, false);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            if (view == null) view = GetComponentInChildren<ToastView>(true);
        }

        private void OnEnable()
        {
            if (_instance != this) return;
            ToastData.OnToast += HandleToast;
        }

        private void OnDisable()
        {
            if (_instance != this) return;
            ToastData.OnToast -= HandleToast;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void HandleToast(string text, ToastType type) => view?.Show(text, type);
    }
}
