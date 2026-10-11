using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    public class LevelScoreController : MonoBehaviour
    {
        [SerializeField] private LevelScoreView _scoreView;

        void OnEnable()
        {
            ScoreManager.Instance.OnScoreChanged += HandleScoreChanged;
        }

        void OnDisable()
        {
            ScoreManager.Instance.OnScoreChanged -= HandleScoreChanged;
        }

        private void HandleScoreChanged(int newScore)
        {
            _scoreView.UpdateScore(newScore);
        }
    }
}
