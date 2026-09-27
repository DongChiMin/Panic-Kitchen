using UnityEngine;

public class ProfileController : MonoBehaviour
{
    [SerializeField] private ProfileView view;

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
        LoadProfile();
    }

    private void LoadProfile()
    {
        string playerName = PlayerPrefs.GetString("PlayerName", "Chef Anonymous");
        int    level      = PlayerPrefs.GetInt("PlayerLevel", 1);
        int    totalGames = PlayerPrefs.GetInt("TotalGames", 0);
        int    totalWins  = PlayerPrefs.GetInt("TotalWins", 0);

        view.SetProfile(playerName, level, totalGames, totalWins);
    }

    private void OnBackClicked()
    {
        gameObject.SetActive(false);
    }
}
