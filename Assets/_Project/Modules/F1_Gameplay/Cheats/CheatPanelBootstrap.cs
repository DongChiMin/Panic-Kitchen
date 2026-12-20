#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PanicKitchen.Cheats
{
    /// <summary>
    /// Dựng cheat panel sống xuyên scene và lắng nghe phím tắt. Chỉ tồn tại ở Editor / Development Build.
    /// PHÍM TẮT: ` (Backquote, phím dưới Esc) — mở/đóng panel. Không mở khi đang gõ vào ô input.
    /// </summary>
    public sealed class CheatPanelBootstrap : MonoBehaviour
    {
        public const string PrefabPath = "CheatPanel";
        private CheatPanelView _view;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            var prefab = Resources.Load<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("CheatPanel prefab missing (menu PanicKitchen/Cheats/Build Panel Prefab).");
                return;
            }

            var canvasObject = new GameObject("PersistentCheatCanvas", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CheatPanelBootstrap));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 32000; // trên mọi UI khác (Confirm = 1050)
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            DontDestroyOnLoad(canvasObject);

            var instance = Instantiate(prefab, canvasObject.transform, false);
            canvasObject.GetComponent<CheatPanelBootstrap>()._view = instance.GetComponent<CheatPanelView>();
        }

        private void Update()
        {
            EnsureEventSystem();
            var keyboard = Keyboard.current;
            if (keyboard == null || _view == null || !keyboard.backquoteKey.wasPressedThisFrame) return;
            if (!_view.IsOpen && IsTypingInInputField()) return;
            _view.Toggle();
        }

        private static bool IsTypingInInputField()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == null) return false;
            var tmp = selected.GetComponent<TMPro.TMP_InputField>();
            return (tmp != null && tmp.isFocused) || selected.GetComponent<InputField>() != null;
        }

        // Scene không có EventSystem (vd test trực tiếp Gameplay) thì panel không bấm/kéo được → tự thêm một cái.
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("CheatEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(go);
        }
    }
}
#endif
