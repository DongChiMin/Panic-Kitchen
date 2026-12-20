using System;
using DongChiMin.Shared;
using PanicKitchen.Menu.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>Overlay xác nhận tồn tại xuyên scene (tạo từ Resources/ConfirmPanel), nhận yêu cầu từ <see cref="ConfirmData"/>.</summary>
    [DefaultExecutionOrder(-900)]
    public sealed class ConfirmController : MonoBehaviour
    {
        private static ConfirmController _instance;
        [SerializeField] private ConfirmView view;
        private Action _pending;
        private Action _pendingCancel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreatePersistentOverlay()
        {
            var prefab = Resources.Load<GameObject>("ConfirmPanel");
            if (prefab == null)
            {
                Debug.LogError("ConfirmPanel prefab is missing from Resources.");
                return;
            }

            var canvasObject = new GameObject("PersistentConfirmCanvas", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1050;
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
            if (view == null) view = GetComponentInChildren<ConfirmView>(true);
        }

        private void OnEnable()
        {
            if (_instance != this || view == null) return;
            ConfirmData.OnAsk += HandleAsk;
            view.ConfirmButton.onClick.AddListener(OnConfirm);
            view.CancelButton.onClick.AddListener(OnCancel);
        }

        private void OnDisable()
        {
            if (_instance != this || view == null) return;
            ConfirmData.OnAsk -= HandleAsk;
            view.ConfirmButton.onClick.RemoveListener(OnConfirm);
            view.CancelButton.onClick.RemoveListener(OnCancel);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void HandleAsk(string title, string message, string confirmLabel, Action onConfirm)
        {
            _pending = onConfirm;
            _pendingCancel = ConfirmData.TakeCancelCallback();
            view.SetPositiveStyle(ConfirmData.TakePositiveStyle());
            view.Show(title, message, confirmLabel);
        }

        private void OnConfirm()
        {
            var action = _pending;
            _pending = null;
            _pendingCancel = null;
            view.Hide();
            action?.Invoke();
        }

        private void OnCancel()
        {
            var cancel = _pendingCancel;
            _pending = null;
            _pendingCancel = null;
            view.Hide();
            cancel?.Invoke();
        }
    }
}
