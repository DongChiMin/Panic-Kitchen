using DG.Tweening;
using PanicKitchen.Feel;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// Hiển thị đồng hồ đếm ngược của level.
    /// View chỉ nhận giá trị đã tính sẵn từ Controller và lo phần trình diễn (DOTween).
    /// Mọi tween đều dùng SetUpdate(true) để UI vẫn chạy khi Time.timeScale = 0 (lúc pause).
    /// </summary>
    public class LevelTimerUIView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TextMeshProUGUI _textTimer;
        [SerializeField] private Slider _slider;
        [Tooltip("Transform chịu hiệu ứng nhảy số mỗi giây. Để trống thì dùng transform của Text.")]
        [SerializeField] private RectTransform _timerRoot;
        [Tooltip("Icon đồng hồ: lắc theo giai đoạn (bình thường / gấp gáp / nguy kịch). Panel không còn bị scale.")]
        [SerializeField] private RectTransform _icon;
        [SerializeField] private Image _fillImage;

        [Header("Gap Number Effect")]
        [Tooltip("Scale phóng to mỗi khi số giây đổi. Đặt bằng 1 để tắt hiệu ứng nhảy số.")]
        [SerializeField] private float _tickPunchScale = 1.15f;
        [SerializeField] private float _tickPunchDuration = 0.18f;
        [SerializeField] private Ease _tickPunchEase = Ease.OutQuad;

        [Header("Urgent Effect")]
        [Tooltip("Ngưỡng thời gian còn lại (giây) để bắt đầu hiệu ứng gấp gáp.")]
        [SerializeField] private float _urgentThreshold = 30f;
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _urgentColor = new Color(1f, 0.25f, 0.2f, 1f);
        [Tooltip("Số giây cuối cùng: icon lắc nhanh hơn và phình nhịp tim.")]
        [SerializeField] private float _criticalThreshold = 10f;
        [Tooltip("Từ giây này trở xuống phát tiếng tích tắc mỗi giây (cũng là nhịp đập của vignette giờ cao điểm).")]
        [SerializeField] private float _tickSoundThreshold = 20f;

        [Header("Icon Animation (góc xoay độ, nửa chu kỳ giây)")]
        [SerializeField] private float _normalAngle = 4f;
        [SerializeField] private float _normalHalfPeriod = 0.5f;
        [SerializeField] private float _urgentAngle = 8f;
        [SerializeField] private float _urgentHalfPeriod = 0.2f;
        [SerializeField] private float _criticalAngle = 12f;
        [SerializeField] private float _criticalHalfPeriod = 0.12f;
        [SerializeField] private float _criticalScale = 1.12f;

        [Header("Slider Transition")]
        [Tooltip("Thời gian slider đuổi theo giá trị mới. 0 = cập nhật tức thời.")]
        [SerializeField] private float _sliderLerpDuration = 0.15f;
        [SerializeField] private Color _sliderNormalColor = Color.white;
        [SerializeField] private Color _sliderUrgentColor = new Color(1f, 0.25f, 0.2f, 1f);

        private Tween _tickPunchTween;
        private Tween _iconTween;
        private Tween _iconScaleTween;
        private Tween _sliderTween;
        private Tween _sliderColorTween;
        private Tween _textColorTween;

        private const float EndingThreshold = 20f;
        private bool _endingRaised;
        private int _lastDisplayedSeconds = -1;
        private int _iconStage = -1; // 0 bình thường, 1 gấp gáp, 2 nguy kịch
        private bool _isUrgent;
        private bool _isCritical;

        /// <summary>Khởi tạo trạng thái ban đầu cho một lượt chơi mới.</summary>
        public void Initialize(float totalTime)
        {
            KillAllTweens();

            ResetRootTransform();

            _lastDisplayedSeconds = -1;
            _isUrgent = false;
            _isCritical = false;
            _iconStage = -1;

            if (_icon != null && _icon.TryGetComponent(out Image iconImage)) iconImage.color = Color.white;
            if (_textTimer != null) _textTimer.color = _normalColor;
            if (_fillImage != null) _fillImage.color = _sliderNormalColor;

            UpdateTimerUI(1f, totalTime);
        }

        /// <summary>
        /// Cập nhật UI theo giá trị đã tính từ server time.
        /// </summary>
        /// <param name="progress">Tiến độ còn lại, 0..1 (1 = còn đầy thời gian).</param>
        /// <param name="timeRemaining">Thời gian còn lại tính bằng giây.</param>
        public void UpdateTimerUI(float progress, float timeRemaining)
        {
            progress = Mathf.Clamp01(progress);
            timeRemaining = Mathf.Max(0f, timeRemaining);

            UpdateSlider(progress);
            UpdateTimerText(timeRemaining);
            UpdateUrgency(timeRemaining);
        }

        /// <summary>Chạy hiệu ứng khi hết giờ.</summary>
        public void PlayTimeUp()
        {
            KillIconTweens();
            _iconStage = -1;
            if (_icon == null) return;

            _icon.localRotation = Quaternion.identity;
            _icon.localScale = Vector3.one;
            _iconTween = _icon.DOPunchScale(Vector3.one * 0.5f, 0.6f, 8, 1f).SetUpdate(true).SetLink(gameObject);
        }

        private void SetIconStage(int stage)
        {
            if (_icon == null || stage == _iconStage) return;
            _iconStage = stage;
            KillIconTweens();

            float angle = stage == 2 ? _criticalAngle : stage == 1 ? _urgentAngle : _normalAngle;
            float half = stage == 2 ? _criticalHalfPeriod : stage == 1 ? _urgentHalfPeriod : _normalHalfPeriod;

            _icon.localRotation = Quaternion.Euler(0f, 0f, -angle);
            _iconTween = _icon.DOLocalRotate(new Vector3(0f, 0f, angle), half)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);

            if (stage == 2)
            {
                _iconScaleTween = _icon.DOScale(_criticalScale, 0.25f)
                    .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
            }

            if (_icon.TryGetComponent(out Image iconImage))
                iconImage.DOColor(stage == 0 ? Color.white : _urgentColor, 0.25f).SetUpdate(true).SetLink(gameObject);
        }

        private void KillIconTweens()
        {
            _iconTween?.Kill();
            _iconScaleTween?.Kill();
            _iconTween = null;
            _iconScaleTween = null;
            if (_icon != null)
            {
                _icon.localRotation = Quaternion.identity;
                _icon.localScale = Vector3.one;
            }
        }

        private void UpdateSlider(float progress)
        {
            if (_slider == null) return;

            _sliderTween?.Kill();

            if (_sliderLerpDuration <= 0f)
            {
                _slider.value = progress;
                return;
            }

            _sliderTween = _slider
                .DOValue(progress, _sliderLerpDuration)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        private void UpdateTimerText(float timeRemaining)
        {
            // Chỉ chạy hiệu ứng nhảy số khi giây thực sự đổi, tránh punch mỗi frame.
            int displayedSeconds = Mathf.CeilToInt(timeRemaining);

            if (timeRemaining > EndingThreshold) _endingRaised = false;
            else if (!_endingRaised && timeRemaining > 0f)
            {
                _endingRaised = true;
                GameFeelEvents.Raise(FeelEvent.LevelEnding, Vector3.zero);
            }

            if (displayedSeconds != _lastDisplayedSeconds)
            {
                _lastDisplayedSeconds = displayedSeconds;
                PlayTickPunch();
                if (timeRemaining <= _tickSoundThreshold && timeRemaining > 0f)
                {
                    GameFeelEvents.Raise(FeelEvent.TimerTick, Vector3.zero); // beep mỗi giây ở 20s cuối
                }
            }

            if (_textTimer != null)
            {
                _textTimer.text = FormatTime(timeRemaining, _urgentThreshold);
            }
        }

        private void PlayTickPunch()
        {
            if (_tickPunchScale <= 1f) return;

            RectTransform target = ResolveTickRoot();
            if (target == null) return;

            _tickPunchTween?.Kill();

            target.localScale = Vector3.one;
            _tickPunchTween = target
                .DOPunchScale(Vector3.one * (_tickPunchScale - 1f), _tickPunchDuration, 1, 0f)
                .SetEase(_tickPunchEase)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        private void UpdateUrgency(float timeRemaining)
        {
            bool urgent = timeRemaining <= _urgentThreshold;
            bool critical = timeRemaining <= _criticalThreshold;

            // Đổi màu khi vào / rời trạng thái gấp gáp.
            if (urgent != _isUrgent)
            {
                _isUrgent = urgent;
                TweenTextColor(urgent ? _urgentColor : _normalColor);
                TweenSliderColor(urgent ? _sliderUrgentColor : _sliderNormalColor);
                if (urgent)
                {
                    GameFeelEvents.Raise(FeelEvent.TimerTick, Vector3.zero); // beep cảnh báo khi chạm mốc 30s
                }
            }

            _isCritical = critical;
            SetIconStage(critical ? 2 : urgent ? 1 : 0);
        }

        /// <summary>Transform cho hiệu ứng nhảy số; ưu tiên _timerRoot, không có thì lấy transform của Text.</summary>
        private RectTransform ResolveTickRoot()
        {
            if (_timerRoot != null) return _timerRoot;
            return _textTimer != null ? _textTimer.rectTransform : null;
        }

        private void TweenTextColor(Color targetColor)
        {
            if (_textTimer == null) return;

            _textColorTween?.Kill();
            _textColorTween = _textTimer
                .DOColor(targetColor, 0.25f)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        private void TweenSliderColor(Color targetColor)
        {
            if (_fillImage == null) return;

            _sliderColorTween?.Kill();
            _sliderColorTween = _fillImage
                .DOColor(targetColor, 0.25f)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        /// <summary>
        /// Dừng mọi hiệu ứng, trả transform về trạng thái gốc và quên trạng thái gấp gáp.
        /// Dùng khi pause: lúc resume, UpdateUrgency sẽ tự áp lại màu/nhịp tim theo thời gian còn lại.
        /// </summary>
        public void StopAllEffects()
        {
            KillAllTweens();
            ResetRootTransform();

            _isUrgent = false;
            _isCritical = false;
            _iconStage = -1;
            _lastDisplayedSeconds = -1;
        }

        private void KillAllTweens()
        {
            _tickPunchTween?.Kill();
            _sliderTween?.Kill();
            _sliderColorTween?.Kill();
            _textColorTween?.Kill();
            KillIconTweens();

            _tickPunchTween = null;
            _sliderTween = null;
            _sliderColorTween = null;
            _textColorTween = null;
        }

        private void ResetRootTransform()
        {
            RectTransform tickRoot = ResolveTickRoot();
            if (tickRoot != null)
            {
                tickRoot.DOKill();
                tickRoot.localScale = Vector3.one;
            }
        }

        private static string FormatTime(float timeRemaining, float preciseBelow)
        {
            // Trong vùng gấp gáp hiển thị thêm phần mười giây để thấy rõ đồng hồ đang chạy nhanh cỡ nào.
            if (timeRemaining < preciseBelow)
            {
                return timeRemaining.ToString("00.0");
            }

            int minutes = Mathf.FloorToInt(timeRemaining / 60f);
            int seconds = Mathf.FloorToInt(timeRemaining % 60f);
            return $"{minutes:0}:{seconds:00}";
        }

        private void OnDisable()
        {
            // Kill toàn bộ tween khi view bị ẩn/hủy để không giữ reference tới object đã disable.
            KillAllTweens();
        }
    }
}
