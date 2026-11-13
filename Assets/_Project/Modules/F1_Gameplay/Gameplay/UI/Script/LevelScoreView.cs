using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>Điểm hiện tại + thanh tiến độ với 3 mốc sao (xám → vàng khi đạt).</summary>
    public class LevelScoreView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _scoreText;
        [SerializeField] private TextMeshProUGUI _levelNameText;
        [Header("Mốc sao")]
        [SerializeField] private Slider _progress;
        [SerializeField] private Image[] _stars = new Image[3];
        [SerializeField] private TextMeshProUGUI[] _starLabels = new TextMeshProUGUI[3];
        [SerializeField] private Sprite _starOn;
        [SerializeField] private Sprite _starOff;

        [Header("Đồng xu bay")]
        [Tooltip("Icon đồng xu trên HUD điểm — đích của hiệu ứng đồng xu bay khi giao đúng món.")]
        [SerializeField] private Image _coinIcon;

        private void OnEnable() { if (_coinIcon != null) HudFeedback.ScoreCoin = _coinIcon; }
        private void OnDisable() { if (HudFeedback.ScoreCoin == _coinIcon) HudFeedback.ScoreCoin = null; }

        private readonly int[] _thresholds = new int[3];
        private readonly bool[] _reached = new bool[3];
        private int _max = 1;
        private int _lastScore;
        private bool _initialized;

        /// <summary>Đặt điểm mốc 1/2/3 sao; vị trí mỗi sao trên thanh = mốc / mốc cao nhất.</summary>
        public void SetThresholds(int one, int two, int three)
        {
            _thresholds[0] = one; _thresholds[1] = two; _thresholds[2] = three;
            _max = Mathf.Max(1, one, two, three);

            for (int i = 0; i < _stars.Length; i++)
            {
                var rt = (RectTransform)_stars[i].transform;
                float x = Mathf.Clamp01((float)_thresholds[i] / _max);
                rt.anchorMin = new Vector2(x, rt.anchorMin.y);
                rt.anchorMax = new Vector2(x, rt.anchorMax.y);
                rt.anchoredPosition = new Vector2(0f, rt.anchoredPosition.y);
                if (_starLabels[i] != null) _starLabels[i].text = _thresholds[i].ToString();
            }
            Refresh(_lastScore, false);
        }

        public void SetLevelName(string levelName)
        {
            if (_levelNameText != null) _levelNameText.text = levelName;
        }

        public void UpdateScore(int newScore)
        {
            _scoreText.text = $"{newScore}";

            // Nhảy số khi điểm tăng (bỏ qua lần gán đầu / reset về 0)
            if (_initialized && newScore > _lastScore)
            {
                _scoreText.transform.DOKill(true);
                _scoreText.transform
                    .DOPunchScale(Vector3.one * 0.3f, 0.35f, 6, 0.6f)
                    .SetUpdate(true)
                    .SetLink(gameObject);
            }

            Refresh(newScore, _initialized);
            _lastScore = newScore;
            _initialized = true;
        }

        private void Refresh(int score, bool animate)
        {
            if (_progress != null)
            {
                float target = Mathf.Clamp01((float)score / _max);
                _progress.DOKill();
                if (animate) _progress.DOValue(target, 0.3f).SetUpdate(true).SetLink(gameObject);
                else _progress.value = target;
            }

            for (int i = 0; i < _stars.Length; i++)
            {
                bool reached = score >= _thresholds[i] && _thresholds[i] > 0;
                _stars[i].sprite = reached ? _starOn : _starOff;
                if (reached && !_reached[i] && animate)
                {
                    _stars[i].transform.DOKill(true);
                    _stars[i].transform.DOPunchScale(Vector3.one * 0.6f, 0.5f, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
                }
                _reached[i] = reached;
            }
        }
    }
}
