using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// Hiệu ứng phản hồi HUD dùng chung (chữ bay, rung, flash toàn màn hình).
    /// Tự tạo canvas overlay riêng khi cần nên không phải sửa scene; chỉ trình diễn, không đụng logic.
    /// Mọi tween SetUpdate(true) để vẫn chạy khi timeScale = 0.
    /// </summary>
    public static class HudFeedback
    {
        private const string FontResourcePath = "UI/FarmUI_Lilita SDF";

        private static Canvas _canvas;
        private static Image _flash;
        private static TMP_FontAsset _font;

        public static void FloatingText(string text, Color color, Vector2 screenPosition, float fontSize = 64f, float rise = 120f)
        {
            Canvas canvas = EnsureCanvas();
            var go = new GameObject("FloatingText", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(CanvasGroup));
            go.transform.SetParent(canvas.transform, false);

            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(700f, 140f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, screenPosition, null, out Vector2 local);
            rect.anchoredPosition = local;
            rect.localScale = Vector3.zero;

            var label = go.GetComponent<TextMeshProUGUI>();
            if (_font != null) label.font = _font;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.outlineWidth = 0.25f;
            label.outlineColor = new Color32(30, 20, 10, 255);

            var group = go.GetComponent<CanvasGroup>();
            Sequence seq = DOTween.Sequence().SetUpdate(true).SetLink(go);
            seq.Append(rect.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
            seq.Join(rect.DOAnchorPosY(local.y + rise, 1.1f).SetEase(Ease.OutCubic));
            seq.Insert(0.7f, group.DOFade(0f, 0.4f));
            seq.OnComplete(() => Object.Destroy(go));
        }

        public static void FloatingTextAtRect(string text, Color color, RectTransform anchor, float fontSize = 64f)
        {
            Vector2 screen = anchor != null
                ? RectTransformUtility.WorldToScreenPoint(null, anchor.position)
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.6f);
            FloatingText(text, color, screen, fontSize);
        }

        /// <summary>Icon đồng xu trên HUD điểm — đích bay của <see cref="FlyCoins"/> (LevelScoreView tự đăng ký).</summary>
        public static Image ScoreCoin;

        /// <summary>Vài đồng xu toé ra từ một điểm trên màn hình rồi bay về icon điểm. Không có ScoreCoin = bỏ qua.</summary>
        public static void FlyCoins(Vector2 fromScreen, int count = 6)
        {
            if (ScoreCoin == null || ScoreCoin.sprite == null) return;

            Canvas canvas = EnsureCanvas();
            var canvasRect = (RectTransform)canvas.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, fromScreen, null, out Vector2 start);
            Vector2 toScreen = RectTransformUtility.WorldToScreenPoint(null, ScoreCoin.rectTransform.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, toScreen, null, out Vector2 end);

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("FlyCoin", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(canvas.transform, false);
                var rect = (RectTransform)go.transform;
                rect.sizeDelta = new Vector2(64f, 64f);
                rect.anchoredPosition = start;
                rect.localScale = Vector3.zero;
                var image = go.GetComponent<Image>();
                image.sprite = ScoreCoin.sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;

                Vector2 burst = start + Random.insideUnitCircle * 110f;
                Sequence seq = DOTween.Sequence().SetUpdate(true).SetLink(go);
                seq.AppendInterval(i * 0.05f);
                seq.Append(rect.DOScale(1f, 0.18f).SetEase(Ease.OutBack));
                seq.Join(rect.DOAnchorPos(burst, 0.3f).SetEase(Ease.OutCubic));
                seq.Append(rect.DOAnchorPos(end, 0.55f).SetEase(Ease.InQuad));
                seq.Join(rect.DOScale(0.5f, 0.55f));
                seq.OnComplete(() => Object.Destroy(go));
            }
        }

        /// <summary>Rung ngang một RectTransform (đơn sai, chuông hết hạn...).</summary>
        public static void Shake(RectTransform target, float strength = 18f, float duration = 0.35f)
        {
            if (target == null) return;
            target.DOKill(true);
            target.DOShakeAnchorPos(duration, new Vector2(strength, 0f), 24, 0f, false, true)
                .SetUpdate(true)
                .SetLink(target.gameObject);
        }

        /// <summary>Flash màu toàn màn hình rồi mờ dần.</summary>
        public static void Flash(Color color, float duration = 0.35f)
        {
            EnsureCanvas();
            _flash.DOKill();
            _flash.color = color;
            _flash.DOFade(0f, duration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(_flash.gameObject);
        }

        private static Canvas EnsureCanvas()
        {
            if (_canvas != null) return _canvas;

            _font = Resources.Load<TMP_FontAsset>(FontResourcePath);

            var go = new GameObject("HudFeedbackCanvas", typeof(Canvas), typeof(CanvasScaler));
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 40;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var flashGo = new GameObject("Flash", typeof(RectTransform), typeof(Image));
            flashGo.transform.SetParent(go.transform, false);
            var flashRect = (RectTransform)flashGo.transform;
            flashRect.anchorMin = Vector2.zero;
            flashRect.anchorMax = Vector2.one;
            flashRect.offsetMin = flashRect.offsetMax = Vector2.zero;
            _flash = flashGo.GetComponent<Image>();
            _flash.color = Color.clear;
            _flash.raycastTarget = false;

            return _canvas;
        }
    }
}
