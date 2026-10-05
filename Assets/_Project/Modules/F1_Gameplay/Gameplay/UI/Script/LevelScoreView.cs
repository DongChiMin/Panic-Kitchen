using TMPro;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    public class LevelScoreView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _scoreText;

        public void UpdateScore(int newScore)
        {
            _scoreText.text = $"Score: {newScore}";
        }
    }
}
