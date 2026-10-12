using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace PanicKitchen.Menu.Presentation
{
    public class HUDView : MonoBehaviour
    {
        [Header("Game Info")]
        [SerializeField] private TMP_Text   scoreText;
        [SerializeField] private TMP_Text   timerText;

        [Header("Buttons")]
        [SerializeField] private Button     pauseBtn;

        public Button PauseBtn => pauseBtn;

        public void SetScore(int score)
        {
            if (scoreText != null)
                scoreText.text = $"Score: {score}";
        }

        public void SetTimer(float secondsRemaining)
        {
            if (timerText == null) return;

            int minutes = Mathf.FloorToInt(secondsRemaining / 60f);
            int seconds = Mathf.FloorToInt(secondsRemaining % 60f);
            timerText.text = $"{minutes:00}:{seconds:00}";
        }
    }

}
