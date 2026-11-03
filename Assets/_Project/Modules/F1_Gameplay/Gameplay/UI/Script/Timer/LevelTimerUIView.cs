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
        [Tooltip("Transform chịu nhịp tim khi gấp gáp. Nên là cha của _timerRoot để 2 hiệu ứng không tranh nhau scale. Để trống thì dùng _timerRoot.")]
        [SerializeField] private RectTransform _pulseRoot;
        [SerializeField] private Image _fillImage;

        [Header("Gap Number Effect")]
        [Tooltip("Scale phóng to mỗi khi số giây đổi. Đặt bằng 1 để tắt hiệu ứng nhảy số.")]
        [SerializeField] private float _tickPunchScale = 1.15f;
        [SerializeField] private float _tickPunchDuration = 0.18f;
        [SerializeField] private Ease _tickPunchEase = Ease.OutQuad;

        [Header("Urgent Effect")]
        [Tooltip("Ngưỡng thời gian còn lại (giây) để bắt đầu hiệu ứng gấp gáp.")]
        [SerializeField] private float _urgentThreshold = 30f;
        [Tooltip("Chu kỳ nhịp tim khi đã vào trạng thái gấp gáp.")]
        [SerializeField] private float _urgentPulseDuration = 0.5f;
        [SerializeField] private float _urgentPulseScale = 1.08f;
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _urgentColor = new Color(1f, 0.25f, 0.2f, 1f);
        [Tooltip("Số giây cuối cùng: nhịp tim đập nhanh hơn và biên độ lớn hơn.")]
        [SerializeField] private float _criticalThreshold = 10f;

        [Header("Slider Transition")]
        [Tooltip("Thời gian slider đuổi theo giá trị mới. 0 = cập nhật tức thời.")]
        [SerializeField] private float _sliderLerpDuration = 0.15f;
        [SerializeField] private Color _sliderNormalColor = Color.white;
        [SerializeField] private Color _sliderUrgentColor = new Color(1f, 0.25f, 0.2f, 1f);

        private Tween _tickPunchTween;
        private Tween _urgentPulseTween;
        private Tween _sliderTween;
        private Tween _sliderColorTween;
        private Tween _textColorTween;

        private int _lastDisplayedSeconds = -1;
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
            StopUrgentPulse();

            RectTransform target = ResolvePulseRoot();
            if (target == null) return;

            _tickPunchTween?.Kill();
            _tickPunchTween = target
                .DOPunchScale(Vector3.one * 0.35f, 0.45f, 8, 1f)
                .SetUpdate(true)
                .SetLink(gameObject);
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

            if (displayedSeconds != _lastDisplayedSeconds)
            {
                _lastDisplayedSeconds = displayedSeconds;
                PlayTickPunch();
                if (timeRemaining <= _criticalThreshold && timeRemaining > 0f) GameFeelEvents.Raise(FeelEvent.TimerTick, Vector3.zero);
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
            }

            // Nhịp tim chỉ chạy trong vùng gấp gáp, và nhanh hơn khi đã nguy kịch.
            if (critical != _isCritical)
            {
                _isCritical = critical;

                if (critical)
                {
                    StartUrgentPulse(_urgentPulseDuration * 0.5f, _urgentPulseScale + 0.04f);
                }
            }

            if (urgent && !critical && !IsPulseAlive())
            {
                StartUrgentPulse(_urgentPulseDuration, _urgentPulseScale);
            }
            else if (!urgent)
            {
                StopUrgentPulse();
            }
        }

        private bool IsPulseAlive() => _urgentPulseTween != null && _urgentPulseTween.IsActive();

        /// <summary>Transform cho hiệu ứng nhảy số; ưu tiên _timerRoot, không có thì lấy transform của Text.</summary>
        private RectTransform ResolveTickRoot()
        {
            if (_timerRoot != null) return _timerRoot;
            return _textTimer != null ? _textTimer.rectTransform : null;
        }

        /// <summary>Transform cho nhịp tim; ưu tiên _pulseRoot để không đụng vào hiệu ứng nhảy số.</summary>
        private RectTransform ResolvePulseRoot()
        {
            return _pulseRoot != null ? _pulseRoot : _timerRoot;
        }

        private void StartUrgentPulse(float duration, float scale)
        {
            RectTransform target = ResolvePulseRoot();
            if (target == null || duration <= 0f) return;

            StopUrgentPulse();

            target.localScale = Vector3.one;
            _urgentPulseTween = target
                .DOScale(scale, duration * 0.5f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        private void StopUrgentPulse()
        {
            _urgentPulseTween?.Kill();
            _urgentPulseTween = null;

            RectTransform target = ResolvePulseRoot();
            if (target != null) target.localScale = Vector3.one;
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
            _lastDisplayedSeconds = -1;
        }

        private void KillAllTweens()
        {
            _tickPunchTween?.Kill();
            _urgentPulseTween?.Kill();
            _sliderTween?.Kill();
            _sliderColorTween?.Kill();
            _textColorTween?.Kill();

            _tickPunchTween = null;
            _urgentPulseTween = null;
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

            // _pulseRoot có thể trùng _timerRoot, lúc đó đã reset ở trên rồi.
            RectTransform pulseRoot = ResolvePulseRoot();
            if (pulseRoot != null && pulseRoot != tickRoot)
            {
                pulseRoot.DOKill();
                pulseRoot.localScale = Vector3.one;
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
