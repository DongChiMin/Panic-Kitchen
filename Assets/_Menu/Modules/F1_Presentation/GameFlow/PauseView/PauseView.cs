using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PauseView : MonoBehaviour
{
    [SerializeField] private Button     resumeBtn;
    [SerializeField] private Button     settingBtn;
    [SerializeField] private Button     quitToMenuBtn;

    public Button ResumeBtn     => resumeBtn;
    public Button SettingBtn    => settingBtn;
    public Button QuitToMenuBtn => quitToMenuBtn;
}
