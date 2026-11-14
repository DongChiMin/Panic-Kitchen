using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    public class LevelScoreController : MonoBehaviour
    {
        [SerializeField] private LevelScoreView _scoreView;
        [SerializeField] private LevelSO _levelData;

        private ScoreManager _subscribed;

        void OnEnable()
        {
            // Mốc sao đọc từ LevelSO của level đang chơi (cùng cách OrderManager / Timer lấy level), nhân theo số người chơi.
            var level = GameplayLevelSelection.Resolve(_levelData);
            if (level != null)
            {
                int[] thresholds = level.GetStarThresholds(SessionPlayerCount.Current);
                _scoreView.SetThresholds(thresholds[0], thresholds[1], thresholds[2]);
                _scoreView.SetLevelName(level.levelName);
            }

            TrySubscribe();
        }

        // Thứ tự Awake/OnEnable giữa các object trong scene không cố định: ScoreManager có thể chưa có Instance lúc OnEnable
        // (vào lại trận sau khi rời giữa chừng thì HUD điểm chết) → thử lại ở Start.
        void Start() => TrySubscribe();

        void OnDisable()
        {
            if (_subscribed != null) _subscribed.OnScoreChanged -= HandleScoreChanged;
            _subscribed = null;
        }

        private void TrySubscribe()
        {
            if (_subscribed != null || ScoreManager.Instance == null) return;
            _subscribed = ScoreManager.Instance;
            _subscribed.OnScoreChanged += HandleScoreChanged;
        }

        private void HandleScoreChanged(int newScore)
        {
            _scoreView.UpdateScore(newScore);
        }
    }
}
