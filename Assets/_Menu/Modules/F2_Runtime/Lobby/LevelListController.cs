using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Runtime
{
    public class LevelListController : MonoBehaviour
    {
        [SerializeField] private Button btn_CloseBackground;
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private PanelController panelController;
        [SerializeField] private LobbyController lobbyController;

        private void Awake()
        {
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
            if (lobbyController == null) lobbyController = FindAnyObjectByType<LobbyController>(FindObjectsInactive.Include);

            if (levelButtons == null || levelButtons.Length == 0)
            {
                levelButtons = GetComponentsInChildren<Button>(true);
            }
        }

        private void OnEnable()
        {
            if (btn_CloseBackground != null)
                btn_CloseBackground.onClick.AddListener(OnCloseClicked);

            if (levelButtons != null)
            {
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    int index = i + 1;
                    var btn = levelButtons[i];
                    if (btn != null && btn != btn_CloseBackground)
                    {
                        btn.onClick.AddListener(() => OnLevelSelected($"Level {index}"));
                    }
                }
            }
        }

        private void OnDisable()
        {
            if (btn_CloseBackground != null)
                btn_CloseBackground.onClick.RemoveListener(OnCloseClicked);

            if (levelButtons != null)
            {
                foreach (var btn in levelButtons)
                {
                    if (btn != null) btn.onClick.RemoveAllListeners();
                }
            }
        }

        private async void OnLevelSelected(string levelName)
        {
            if (lobbyController == null) lobbyController = FindAnyObjectByType<LobbyController>(FindObjectsInactive.Include);
            if (lobbyController != null)
            {
                lobbyController.SetSelectedLevel(levelName);
            }

            string code = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            if (!string.IsNullOrEmpty(code))
            {
                try
                {
                    await LobbyApiClient.SetMapAsync(code, levelName);
                }
                catch { }
            }

            OnCloseClicked();
        }

        private void OnCloseClicked()
        {
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
            if (panelController != null)
            {
                panelController.SetOnLobbyMenu(LobbyMenu.Lobby);
            }
        }
    }
}
