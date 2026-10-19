using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections.Generic;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Runtime
{
    public class LevelListController : MonoBehaviour
    {
        [SerializeField] private Button btn_CloseBackground;
        [SerializeField] private MenuPanelEvent levelListPanelEvent;
        [SerializeField] private MenuPanelEvent lobbyPanelEvent;
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private LobbyController lobbyController;
        private readonly Dictionary<Button, UnityAction> levelHandlers = new();

        private void Awake()
        {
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
                levelHandlers.Clear();
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    int index = i + 1;
                    var btn = levelButtons[i];
                    if (btn != null && btn != btn_CloseBackground)
                    {
                        UnityAction handler = () => OnLevelSelected($"Level {index}");
                        levelHandlers.Add(btn, handler);
                        btn.onClick.AddListener(handler);
                    }
                }
            }
        }

        private void OnDisable()
        {
            if (btn_CloseBackground != null)
                btn_CloseBackground.onClick.RemoveListener(OnCloseClicked);

            foreach (var entry in levelHandlers)
            {
                if (entry.Key != null) entry.Key.onClick.RemoveListener(entry.Value);
            }
            levelHandlers.Clear();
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
            levelListPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => lobbyPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }
    }
}
