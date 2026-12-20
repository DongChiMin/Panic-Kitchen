using UnityEngine;
using UnityEngine.EventSystems;

namespace PanicKitchen.Cheats
{
    /// <summary>Gắn vào thanh tiêu đề: kéo thanh này sẽ kéo cả panel, giữ panel trong màn hình.</summary>
    public sealed class CheatPanelDrag : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        [SerializeField] private RectTransform panel;
        private RectTransform _canvasRect;
        private Canvas _canvas;
        private Vector2 _offset;

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
            _canvasRect = _canvas != null ? _canvas.rootCanvas.transform as RectTransform : null;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_canvasRect == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, eventData.position, null, out var local);
            _offset = (Vector2)panel.localPosition - local;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_canvasRect == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, eventData.position, null, out var local);
            Vector2 target = local + _offset;
            // Giữ tâm panel trong canvas để không kéo mất thanh tiêu đề ra ngoài màn hình.
            Rect bounds = _canvasRect.rect;
            target.x = Mathf.Clamp(target.x, bounds.xMin, bounds.xMax);
            target.y = Mathf.Clamp(target.y, bounds.yMin, bounds.yMax);
            panel.localPosition = target;
        }
    }
}
