using System.Collections.Generic;
using UnityEngine;

public class LeaderBoardController : MonoBehaviour
{
    [SerializeField] private LeaderBoardView view;

    private void OnEnable()
    {
        view.BackBtn.onClick.AddListener(OnBackClicked);
    }

    private void OnDisable()
    {
        view.BackBtn.onClick.RemoveListener(OnBackClicked);
    }

    private void Start()
    {
        LoadLeaderBoard();
    }

    private void LoadLeaderBoard()
    {
        var entries = new List<(string name, int score)>
        {
            ("Chef Master",  9500),
            ("Kitchen King", 8200),
            ("Soup Queen",   7800),
            ("Fast Fingers", 7100),
            ("You",          PlayerPrefs.GetInt("BestScore", 0))
        };

        view.RefreshLeaderBoard(entries);
    }

    private void OnBackClicked()
    {
        gameObject.SetActive(false);
    }
}
