using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileView : MonoBehaviour
{
    [Header("Profile Info")]
    [SerializeField] private TMP_Text   playerNameText;
    [SerializeField] private TMP_Text   playerLevelText;
    [SerializeField] private Image      avatarImage;

    [Header("Stats")]
    [SerializeField] private TMP_Text   totalGamesText;
    [SerializeField] private TMP_Text   totalWinsText;

    [Header("Buttons")]
    [SerializeField] private Button     backBtn;

    public Button   BackBtn         => backBtn;
    public TMP_Text PlayerNameText  => playerNameText;
    public TMP_Text PlayerLevelText => playerLevelText;

    public void SetProfile(string playerName, int level, int totalGames, int wins)
    {
        if (playerNameText  != null) playerNameText.text  = playerName;
        if (playerLevelText != null) playerLevelText.text = $"Level {level}";
        if (totalGamesText  != null) totalGamesText.text  = $"Games: {totalGames}";
        if (totalWinsText   != null) totalWinsText.text   = $"Wins: {wins}";
    }
}
