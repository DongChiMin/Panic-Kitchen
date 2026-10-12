using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace PanicKitchen.Menu.Presentation
{
    public class LeaderBoardView : MonoBehaviour
    {
        [Header("List")]
        [SerializeField] private Transform   entryParent;
        [SerializeField] private GameObject  entryPrefab;

        [Header("Buttons")]
        [SerializeField] private Button      backBtn;

        public Button BackBtn => backBtn;

        public void RefreshLeaderBoard(System.Collections.Generic.List<(string name, int score)> entries)
        {
            foreach (Transform child in entryParent)
                Destroy(child.gameObject);

            int rank = 1;
            foreach ((string name, int score) in entries)
            {
                GameObject go    = Instantiate(entryPrefab, entryParent);
                TMP_Text[] texts = go.GetComponentsInChildren<TMP_Text>();

                if (texts.Length >= 2)
                {
                    texts[0].text = $"#{rank} {name}";
                    texts[1].text = score.ToString();
                }

                rank++;
            }
        }
    }

}
