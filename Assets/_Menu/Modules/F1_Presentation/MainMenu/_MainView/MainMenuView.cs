using UnityEngine;
using UnityEngine.UI;

public class MainMenuView : MonoBehaviour
{
    [SerializeField] private Button playBtn;
    [SerializeField] private Button profileBtn;
    [SerializeField] private Button settingBtn;
    [SerializeField] private Button leaderBoardBtn;
    [SerializeField] private Button exitBtn;

    public Button PlayBtn => playBtn;
    public Button ProfileBtn => profileBtn;
    public Button SettingBtn => settingBtn;
    public Button LearderBoardBtn => leaderBoardBtn;
    public Button ExitBtn => exitBtn;
        
}
