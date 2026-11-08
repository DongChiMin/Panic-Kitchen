using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;
namespace PanicKitchen.Menu.Runtime
{
    /// <summary>
    /// Mở/đóng một panel loading. Khi loading hiện thì mờ dần rồi tắt mọi canvas UI/HUD khác
    /// (trừ canvas chứa loading và các overlay xuyên scene như toast/confirm), đóng loading thì bật lại và hiện dần.
    /// </summary>
    public class LoadingUIController: MonoBehaviour
    {
        private const float FadeSeconds = 0.22f;

        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private LoadingView view;

        private bool _isOpen;

        private sealed class HiddenCanvas
        {
            public Canvas Canvas;
            public CanvasGroup Group;
            public float Alpha;
        }

        // Dùng chung giữa các panel loading (nhỏ + toàn màn hình) để không bật lại UI khi còn một loading đang mở.
        private static readonly List<HiddenCanvas> Hidden = new();
        private static int _openCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Hidden.Clear();
            _openCount = 0;
        }

        private void OnEnable()
        {
            if (panelEvent != null) panelEvent.Register(OnLoading);
        }

        private void OnDisable()
        {
            if (panelEvent != null) panelEvent.Unregister(OnLoading);

            // Scene bị unload khi loading còn mở (vd thoát Gameplay): trả lại count static, nếu không canvas HUD
            // của lần vào sau sẽ bị ẩn mãi vì _openCount không bao giờ về 0.
            if (_isOpen)
            {
                _isOpen = false;
                _openCount = Mathf.Max(0, _openCount - 1);
                if (_openCount == 0) RestoreCanvases();
            }
        }

        private void OnLoading(MenuPanelCommand command)
        {
            if (view == null) return;
            var group = view.GetComponent<CanvasGroup>();

            if (command.action == MenuPanelAction.Open)
            {
                if (!_isOpen) _openCount++;
                _isOpen = true;
                HideOtherCanvases();
                if (!view.gameObject.activeSelf)
                    view.gameObject.SetActive(true);
                if (group != null)
                {
                    DOTween.Kill(group);
                    group.alpha = 0f;
                    group.DOFade(1f, FadeSeconds).SetUpdate(true).SetTarget(group).SetLink(group.gameObject);
                }
                view.Show();
                return;
            }

            bool wasOpen = _isOpen;
            _isOpen = false;
            int remaining = group != null ? 2 : 1; // chờ cả hiệu ứng của panel lẫn fade nền
            void Finish()
            {
                if (--remaining > 0) return;
                view.gameObject.SetActive(false);
                if (wasOpen) _openCount = Mathf.Max(0, _openCount - 1);
                if (_openCount == 0) RestoreCanvases();
                command.onComplete?.Invoke();
            }

            view.Hide(Finish);
            if (group != null)
            {
                DOTween.Kill(group);
                group.DOFade(0f, FadeSeconds).SetUpdate(true).SetTarget(group).SetLink(group.gameObject).OnComplete(Finish);
            }
        }

        private void HideOtherCanvases()
        {
            var own = view.GetComponentInParent<Canvas>();
            own = own != null ? own.rootCanvas : null;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || !canvas.enabled || canvas == own) continue;
                if (canvas.name.StartsWith("Persistent")) continue; // toast/confirm vẫn phải thấy được
                if (Hidden.Exists(item => item.Canvas == canvas)) continue;

                var group = canvas.GetComponent<CanvasGroup>();
                if (group == null) group = canvas.gameObject.AddComponent<CanvasGroup>();
                var entry = new HiddenCanvas { Canvas = canvas, Group = group, Alpha = group.alpha };
                Hidden.Add(entry);

                DOTween.Kill(group);
                group.interactable = false;
                group.DOFade(0f, FadeSeconds).SetUpdate(true).SetTarget(group).SetLink(canvas.gameObject)
                    .OnComplete(() => { if (canvas != null) canvas.enabled = false; });
            }
        }

        private static void RestoreCanvases()
        {
            foreach (var entry in Hidden)
            {
                if (entry.Canvas == null) continue;
                entry.Canvas.enabled = true;
                if (entry.Group == null) continue;
                DOTween.Kill(entry.Group);
                entry.Group.DOFade(entry.Alpha, FadeSeconds).SetUpdate(true).SetTarget(entry.Group).SetLink(entry.Canvas.gameObject)
                    .OnComplete(() => { if (entry.Group != null) entry.Group.interactable = true; });
            }
            Hidden.Clear();
        }
    }
}
