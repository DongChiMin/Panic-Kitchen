using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileView : MonoBehaviour
{
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text playerDescText;
    [SerializeField] private TMP_Text playerMaxLevelText;
    [SerializeField] private TMP_Text totalGamesText;
    [SerializeField] private TMP_Text starsText;
    [SerializeField] private Image avatarImage;

    [SerializeField] private TMP_InputField editNameInput;
    [SerializeField] private TMP_InputField editDescInput;
    [SerializeField] private Button editAvatarBtn;

    [SerializeField] private Button editBtn;
    [SerializeField] private TMP_Text editBtnText;

    public TMP_Text PlayerNameText => playerNameText;
    public TMP_Text PlayerDescText => playerDescText;
    
    public TMP_InputField EditNameInput => editNameInput;
    public TMP_InputField EditDescInput => editDescInput;
    public Button EditAvatarBtn => editAvatarBtn;
    public Image AvatarImage => avatarImage;

    public Button EditBtn => editBtn;
    public TMP_Text EditBtnText => editBtnText;

    public void SetViewModeData(string playerName, string desc, int maxLevel, int totalGames, int stars)
    {
        if (playerNameText != null) playerNameText.text = playerName;
        if (playerDescText != null) playerDescText.text = desc;
        if (playerMaxLevelText != null) playerMaxLevelText.text = $"{maxLevel}";
        if (totalGamesText != null) totalGamesText.text = $"{totalGames}";
        if (starsText != null) starsText.text = $"{stars}";
    }
}
