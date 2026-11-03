using DG.Tweening;
using TMPro;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    public class LevelScoreView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _scoreText;

        private int _lastScore;
        private bool _initialized;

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

            _lastScore = newScore;
            _initialized = true;
        }
    }
}
