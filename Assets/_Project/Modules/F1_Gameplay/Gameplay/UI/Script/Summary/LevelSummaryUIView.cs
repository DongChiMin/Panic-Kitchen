using System;
using System.Collections.Generic;
using DG.Tweening;
using PanicKitchen.Feel;
using PanicKitchen.Network.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// View của panel tổng kết: TimesUp overlay + Summary panel (4 dòng điểm, Total, 3 sao).
    /// Chỉ lo trình diễn — mọi giá trị do Controller tính và đẩy vào.
    /// Tween dùng SetUpdate(true) để vẫn chạy khi Time.timeScale = 0.
    /// </summary>
    public class LevelSummaryUIView : MonoBehaviour
    {
        [Header("TimesUp References")]
        [SerializeField] private GameObject _timesUpRoot;
        [Tooltip("Ảnh nền đen mờ của màn Time's up. Để trống nếu BG nằm trong _timesUpRoot.")]
        [SerializeField] private CanvasGroup _timesUpBackground;
        [SerializeField] private TextMeshProUGUI _textEndTime;

        [Header("Summary References")]
        [SerializeField] private GameObject _summaryRoot;
        [SerializeField] private CanvasGroup _summaryBackground;
        [SerializeField] private TextMeshProUGUI _textLevelName;

        [Header("Score Rows")]
        [SerializeField] private List<TMP_Text> _rowTexts = new List<TMP_Text>();

        [Header("Total")]
        [SerializeField] private TextMeshProUGUI _textTotal;

        [Header("Stars")]
        [Tooltip("Icon sao sẽ burst khi đạt. Ẩn (scale 0) cho đến lượt của nó.")]
        [SerializeField] private List<RectTransform> _stars = new List<RectTransform>();
        [Tooltip("Text mốc điểm hiển thị dưới mỗi sao (100/200/300). Có thể để trống nếu chưa dựng UI.")]
        [SerializeField] private List<TMP_Text> _starScoreTexts = new List<TMP_Text>();

        [Header("Effect Settings")]
        [SerializeField] private float _backgroundFadeDuration = 0.35f;
        [SerializeField] private float _rowAppearDuration = 0.3f;
        [Tooltip("Khoảng nghỉ giữa từng dòng điểm.")]
        [SerializeField] private float _rowInterval = 0.35f;
        [Tooltip("Scale tăng đột biến của dòng Total.")]
        [SerializeField] private float _totalBurstScale = 1.4f;
        [SerializeField] private float _totalBurstDuration = 0.45f;
        [Tooltip("Khoảng nghỉ giữa Total burst và sao đầu tiên.")]
        [SerializeField] private float _starDelay = 0.4f;
        [SerializeField] private float _starBurstScale = 1.5f;
        [SerializeField] private float _starBurstDuration = 0.35f;
        [Tooltip("Khoảng nghỉ giữa từng sao.")]
        [SerializeField] private float _starInterval = 0.3f;
        [Tooltip("Độ mờ của text mốc điểm khi sao chưa đạt.")]
        [SerializeField] private float _lockedStarAlpha = 0.3f;

        private Sequence _sequence;
        private readonly List<Tween> _tweens = new List<Tween>();

        private void Awake()
        {
            // Root luôn active (listener cần OnEnable); chỉ ẩn 2 màn visual bên trong.
            _timesUpRoot.SetActive(false);
            _summaryRoot.SetActive(false);
        }

        public void ShowTimesUp()
        {
            _timesUpRoot.SetActive(true);
            if (_timesUpBackground != null)
            {
                _timesUpBackground.alpha = 0f;
                Track(_timesUpBackground.DOFade(1f, _backgroundFadeDuration));
            }
            if (_textEndTime != null)
            {
                _textEndTime.transform.localScale = Vector3.zero;
                Track(_textEndTime.transform.DOScale(1f, 0.4f).SetEase(Ease.OutBack));
            }
        }

        public void HideTimesUp()
        {
            if (_timesUpBackground != null)
            {
                Track(_timesUpBackground.DOFade(0f, _backgroundFadeDuration)
                    .OnComplete(() => _timesUpRoot.SetActive(false)));
            }
            else
            {
                _timesUpRoot.SetActive(false);
            }
        }

        public void SetLevelName(string levelName)
        {
            if (_textLevelName != null) _textLevelName.text = levelName;
        }

        public void SetSummaryData(LevelSummaryResult result)
        {
            if (_rowTexts.Count > 0 && _rowTexts[0] != null)
                _rowTexts[0].text = $"Plate delivered : {result.DeliveredCount} x {result.DeliveredScore} = {result.DeliveredScore}";
            if (_rowTexts.Count > 1 && _rowTexts[1] != null)
                _rowTexts[1].text = $"Plate missed : {result.MissedCount} x 0 = {result.MissedScore}";
            if (_rowTexts.Count > 2 && _rowTexts[2] != null)
                _rowTexts[2].text = $"Tips: {result.Tips}";
            if (_textTotal != null)
                _textTotal.text = $"Total: {result.Total}";
        }

        /// <summary>Điền mốc điểm đạt sao vào text dưới mỗi sao (từ LevelSO: 100/200/300).</summary>
        public void SetStarScoreThresholds(int[] thresholds)
        {
            for (int i = 0; i < _starScoreTexts.Count; i++)
            {
                TMP_Text text = _starScoreTexts[i];
                if (text == null) continue;
                text.text = i < thresholds.Length ? thresholds[i].ToString() : string.Empty;
            }
        }

        /// <summary>Chạy trình tự: từng dòng → burst Total → burst từng sao (chỉ sao đạt).</summary>
        public void ShowSummary(int starCount)
        {
            KillAll();
            _summaryRoot.SetActive(true);

            _sequence = DOTween.Sequence().SetUpdate(true);

            // Nền summary fade in
            if (_summaryBackground != null)
            {
                _summaryBackground.alpha = 0f;
                _sequence.Join(_summaryBackground.DOFade(1f, _backgroundFadeDuration));
            }

            // 1. Từng dòng điểm xuất hiện lần lượt
            for (int i = 0; i < _rowTexts.Count; i++)
            {
                TMP_Text row = _rowTexts[i];
                if (row == null) continue;

                row.transform.localScale = Vector3.zero;
                _sequence.Append(row.transform.DOScale(1f, _rowAppearDuration).SetEase(Ease.OutBack));
                _sequence.AppendInterval(_rowInterval);
            }

            // 2. Total burst: phóng to rồi co về
            if (_textTotal != null)
            {
                _textTotal.transform.localScale = Vector3.one;
                _sequence.Append(_textTotal.transform.DOPunchScale(
                    Vector3.one * (_totalBurstScale - 1f), _totalBurstDuration, 6, 0.5f));
                _sequence.AppendInterval(_starDelay);
            }

            // 3. Sao: mọi sao đều hiện từ đầu nhưng mờ (thể hiện level này tối đa N sao);
            //    khi tới lượt, sao đạt burst từ scale 0 lên full + sáng lại.
            for (int i = 0; i < _stars.Count; i++)
            {
                RectTransform star = _stars[i];
                if (star == null) continue;

                star.gameObject.SetActive(true);
                SetStarAlpha(star, _lockedStarAlpha);

                if (i < starCount)
                {
                    int starIndex = i;
                    star.localScale = Vector3.zero;
                    _sequence.AppendCallback(() => { SetStarAlpha(star, 1f); GameFeelEvents.Raise(FeelEvent.StarEarned, Vector3.zero, starIndex); });
                    _sequence.Append(star.DOScale(1f, _starBurstDuration).SetEase(Ease.OutBack));
                    _sequence.AppendInterval(_starInterval);
                }
                else
                {
                    star.localScale = Vector3.one;
                }
            }

            _sequence.Play();
        }

        /// <summary>Đặt độ mờ cho icon sao (Image) và text mốc điểm bên dưới (nếu có).</summary>
        private void SetStarAlpha(RectTransform star, float alpha)
        {
            foreach (Graphic graphic in star.GetComponentsInChildren<Graphic>(true))
            {
                Color color = graphic.color;
                color.a = alpha;
                graphic.color = color;
            }
        }

        private void Track(Tween tween)
        {
            tween.SetUpdate(true).SetLink(gameObject);
            _tweens.Add(tween);
        }

        private void KillAll()
        {
            foreach (Tween tween in _tweens)
            {
                if (tween != null && tween.IsActive()) tween.Kill();
            }
            _tweens.Clear();

            if (_sequence != null)
            {
                if (_sequence.IsActive()) _sequence.Kill();
                _sequence = null;
            }
        }

        private void OnDisable()
        {
            KillAll();
        }
    }
}
