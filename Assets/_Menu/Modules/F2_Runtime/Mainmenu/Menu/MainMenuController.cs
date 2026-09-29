using System.Collections.Generic;
using PanicKitchen.UI;
using UnityEngine;

/// <summary>
/// Attach to: MainMenu_Scene → MainMenuCanvas/MenuRoot
///
/// Setup trong Editor:
///   [0] Play  [1] Profile  [2] Settings  [3] LeaderBoard
/// </summary>
public sealed class MainMenuController : MonoBehaviour
{
    [Header("View")]
    [SerializeField] private MainMenuView view;

    [Header("Sub Views")]
    [SerializeField] private PlayView        playView;
    [SerializeField] private ProfilePanelView profilePanelView;
    [SerializeField] private LeaderBoardView leaderBoardView;
    [SerializeField] private JoinLobbyView   joinLobbyView;
    
    [Header("Auth Integration")]
    [SerializeField] private GameObject loginViewObject;

    [Header("Camera Focus Targets")]
    [Tooltip("[0] Play  [1] Profile  [2] Settings  [3] LeaderBoard")]
    [SerializeField] private List<Transform> buttonTargets = new List<Transform>();

    private SettingPanel _settingPanel;

    private void OnEnable()
    {
        if (view == null) return;

        view.PlayBtn?.onClick.AddListener(OnPlayClicked);
        view.SettingBtn?.onClick.AddListener(OnSettingClicked);
        view.ProfileBtn?.onClick.AddListener(OnProfileClicked);
        view.LearderBoardBtn?.onClick.AddListener(OnLeaderBoardClicked);
        view.ExitBtn?.onClick.AddListener(OnExitClicked);

        if (playView?.BackBtn        != null) playView.BackBtn.onClick.AddListener(OnSubViewBackClicked);
        // Profile Back is handled by ProfilePanelController now
        if (leaderBoardView?.BackBtn != null) leaderBoardView.BackBtn.onClick.AddListener(OnSubViewBackClicked);

        PanicKitchen.Data.GameEvents.OnUserLoggedOut += OnUserLoggedOut;
    }

    private void OnDisable()
    {
        if (view == null) return;

        view.PlayBtn?.onClick.RemoveListener(OnPlayClicked);
        view.SettingBtn?.onClick.RemoveListener(OnSettingClicked);
        view.ProfileBtn?.onClick.RemoveListener(OnProfileClicked);
        view.LearderBoardBtn?.onClick.RemoveListener(OnLeaderBoardClicked);
        view.ExitBtn?.onClick.RemoveListener(OnExitClicked);

        if (playView?.BackBtn        != null) playView.BackBtn.onClick.RemoveListener(OnSubViewBackClicked);
        if (leaderBoardView?.BackBtn != null) leaderBoardView.BackBtn.onClick.RemoveListener(OnSubViewBackClicked);

        UnbindSettingPanel();
        
        PanicKitchen.Data.GameEvents.OnUserLoggedOut -= OnUserLoggedOut;
    }

    private void Start()
    {
        SetAllSubViewsHidden();
    }

    private void OnPlayClicked()
    {
        FocusTarget(0);
        SetAllSubViewsHidden();
        if (playView != null) playView.gameObject.SetActive(true);
    }

    private void OnProfileClicked()
    {
        FocusTarget(1);
        SetAllSubViewsHidden();
        if (profilePanelView != null) profilePanelView.gameObject.SetActive(true);
    }

    private void OnSettingClicked()
    {
        FocusTarget(2);
        SetAllSubViewsHidden();

        if (_settingPanel == null)
            _settingPanel = FindFirstObjectByType<SettingPanel>(FindObjectsInactive.Include);

        if (_settingPanel == null) return;

        BindSettingPanel();
        _settingPanel.gameObject.SetActive(true);
    }

    private void OnLeaderBoardClicked()
    {
        FocusTarget(3);
        SetAllSubViewsHidden();
        if (leaderBoardView != null) leaderBoardView.gameObject.SetActive(true);
    }

    private void OnExitClicked()
    {
        GameFlowManager.Instance.QuitGame();
    }

    private void OnUserLoggedOut()
    {
        // Ẩn toàn bộ Main Menu đi
        gameObject.SetActive(false);
        SetAllSubViewsHidden();
        
        // Bật màn hình Login lên
        if (loginViewObject != null)
        {
            loginViewObject.SetActive(true);
        }
    }

    private void OnSubViewBackClicked()
    {
        SetAllSubViewsHidden();
        MenuCameraController.Instance?.ResetToDefault();
    }

    private void OnSettingBackClicked()
    {
        if (_settingPanel != null) _settingPanel.gameObject.SetActive(false);
        MenuCameraController.Instance?.ResetToDefault();
    }

    private void FocusTarget(int index)
    {
        if (MenuCameraController.Instance == null) return;
        if (index < 0 || index >= buttonTargets.Count || buttonTargets[index] == null) return;
        MenuCameraController.Instance.FocusOnTarget(buttonTargets[index]);
    }

    private void BindSettingPanel()
    {
        if (_settingPanel == null) return;
        if (_settingPanel.BackBtn != null)
        {
            _settingPanel.BackBtn.onClick.RemoveListener(OnSettingBackClicked);
            _settingPanel.BackBtn.onClick.AddListener(OnSettingBackClicked);
        }
        if (_settingPanel.SaveBtn != null)
        {
            _settingPanel.SaveBtn.onClick.RemoveListener(OnSettingBackClicked);
            _settingPanel.SaveBtn.onClick.AddListener(OnSettingBackClicked);
        }
    }

    private void UnbindSettingPanel()
    {
        if (_settingPanel == null) return;
        if (_settingPanel.BackBtn != null) _settingPanel.BackBtn.onClick.RemoveListener(OnSettingBackClicked);
        if (_settingPanel.SaveBtn != null) _settingPanel.SaveBtn.onClick.RemoveListener(OnSettingBackClicked);
    }

    private void SetAllSubViewsHidden()
    {
        if (playView        != null) playView.gameObject.SetActive(false);
        if (profilePanelView != null) profilePanelView.gameObject.SetActive(false);
        if (leaderBoardView != null) leaderBoardView.gameObject.SetActive(false);
        if (joinLobbyView   != null) joinLobbyView.gameObject.SetActive(false);
        if (_settingPanel   != null) _settingPanel.gameObject.SetActive(false);
    }
}
