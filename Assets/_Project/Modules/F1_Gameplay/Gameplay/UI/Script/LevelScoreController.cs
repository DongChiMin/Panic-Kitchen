using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    public class LevelScoreController : MonoBehaviour
    {
        [SerializeField] private LevelScoreView _scoreView;

        void OnEnable()
        {
            ScoreController.Instance.OnScoreChanged += HandleScoreChanged;
        }

        void OnDisable()
        {
            ScoreController.Instance.OnScoreChanged -= HandleScoreChanged;
        }

        private void HandleScoreChanged(int newScore)
        {
            _scoreView.UpdateScore(newScore);
        }
    }
}
