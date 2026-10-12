using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace PanicKitchen.Menu.Presentation
{
    public class ScoreView : MonoBehaviour
    {
        [Header("Score Display")]
        [SerializeField] private TMP_Text       finalScoreText;
        [SerializeField] private Transform      playerResultParent;
        [SerializeField] private GameObject     playerResultPrefab;

        [Header("Buttons")]
        [SerializeField] private Button         playAgainBtn;
        [SerializeField] private Button         mainMenuBtn;

        public Button PlayAgainBtn  => playAgainBtn;
        public Button MainMenuBtn   => mainMenuBtn;

        public void SetFinalScore(int totalScore)
        {
            if (finalScoreText != null)
                finalScoreText.text = $"Total Score: {totalScore}";
        }

        public void RefreshPlayerResults(List<(string name, int score)> results)
        {
            foreach (Transform child in playerResultParent)
                Destroy(child.gameObject);

            foreach ((string name, int score) in results)
            {
                GameObject go    = Instantiate(playerResultPrefab, playerResultParent);
                TMP_Text[] texts = go.GetComponentsInChildren<TMP_Text>();

                if (texts.Length >= 2)
                {
                    texts[0].text = name;
                    texts[1].text = score.ToString();
                }
            }
        }
    }

}
