using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DongChiMin.Shared;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Runtime
{
    public class LevelListController : MonoBehaviour
    {
        [Header("UI Controls")]
        [SerializeField] private Button btn_CloseBackground;
        [SerializeField] private Button btn_Close;
        [SerializeField] private Button btn_Back;
        [SerializeField] private Button btn_Next;
        [SerializeField] private Button btn_Confirm;
        [SerializeField] private Button[] levelButtons;

        [Header("Events & Controllers")]
        [SerializeField] private MenuPanelEvent levelListPanelEvent;
        [SerializeField] private MenuPanelEvent lobbyPanelEvent;
        [SerializeField] private LobbyController lobbyController;
        [SerializeField] private BasePanel basePanel;

        private string _pendingSelectedLevel = string.Empty;
        private const int CardsPerPage = 8;

        private void Awake()
        {
            if (basePanel == null)
            {
                basePanel = GetComponent<BasePanel>();
            }

            if (lobbyController == null)
            {
                lobbyController = FindAnyObjectByType<LobbyController>(FindObjectsInactive.Include);
            }

            if (btn_Close == null)
            {
                var closeT = transform.Find("Panel/Btn_Close");
                if (closeT == null) closeT = transform.Find("Panel/Close");
                if (closeT != null) btn_Close = closeT.GetComponent<Button>();
            }

            if (btn_Confirm == null)
            {
                btn_Confirm = FindButton("Btn_Confirm", "Confirm");
            }

            if (btn_Back == null)
            {
                btn_Back = FindButton("Btn_Back", "Back");
            }

            if (btn_Next == null)
            {
                btn_Next = FindButton("Btn_Next", "Next");
            }

            if (levelButtons == null || levelButtons.Length == 0)
            {
                var buttons = new List<Button>();
                foreach (var b in GetComponentsInChildren<Button>(true))
                {
                    if (IsLevelCardButton(b))
                    {
                        buttons.Add(b);
                    }
                }

                buttons.Sort((left, right) =>
                    left.transform.GetSiblingIndex().CompareTo(right.transform.GetSiblingIndex()));
                levelButtons = buttons.ToArray();
            }
        }

        private void OnEnable()
        {
            if (levelListPanelEvent != null)
            {
                levelListPanelEvent.Register(HandlePanelCommand);
            }

            if (btn_CloseBackground != null)
            {
                btn_CloseBackground.onClick.RemoveListener(OnCloseClicked);
                btn_CloseBackground.onClick.AddListener(OnCloseClicked);
            }

            if (btn_Close != null)
            {
                btn_Close.onClick.RemoveListener(OnCloseClicked);
                btn_Close.onClick.AddListener(OnCloseClicked);
            }

            if (btn_Confirm != null)
            {
                btn_Confirm.onClick.RemoveListener(OnConfirmClicked);
                btn_Confirm.onClick.AddListener(OnConfirmClicked);
            }

            if (btn_Back != null)
            {
                btn_Back.onClick.RemoveListener(OnBackClicked);
                btn_Back.onClick.AddListener(OnBackClicked);
            }

            if (btn_Next != null)
            {
                btn_Next.onClick.RemoveListener(OnNextClicked);
                btn_Next.onClick.AddListener(OnNextClicked);
            }

            UpdateNavigationButtons();

            if (levelButtons != null)
            {
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    int index = i + 1;
                    var btn = levelButtons[i];
                    if (btn != null && btn != btn_CloseBackground && btn != btn_Close)
                    {
                        string levelName = $"Level {index}";

                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() => OnLevelClicked(levelName));
                        ApplyLevelData(btn, levelName, index);
                    }
                }
            }
        }

        private void ApplyLevelData(Button button, string levelName, int index)
        {
            var level = lobbyController != null ? lobbyController.FindLevel(levelName) : null;
            if (level == null && lobbyController != null)
            {
                level = lobbyController.FindLevel($"Level {index}");
            }
            if (level == null)
            {
                return;
            }

            var thumbnail = FindImage(button.transform, "IMG_Level", "Thumbnail", "LevelThumbnail", "Map");
            if (thumbnail != null && level.thumbnail != null)
            {
                thumbnail.sprite = level.thumbnail;
                thumbnail.enabled = true;
            }

            var label = FindText(button.transform, "Label_Lv", "LevelLabel", "LevelName");
            if (label != null)
            {
                label.text = $"LEVEL: {level.unlockOrder:00}";
            }

            var requiredScores = FindTexts(button.transform, "PointRequire", "Score", "Requirement");
            int[] scores = { level.oneStarScore, level.twoStarScore, level.threeStarScore };
            for (int i = 0; i < requiredScores.Count && i < scores.Length; i++)
            {
                requiredScores[i].text = scores[i].ToString();
            }
        }

        private static List<TMP_Text> FindTexts(Transform root, params string[] names)
        {
            var result = new List<TMP_Text>();
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                foreach (var name in names)
                {
                    if (text.name.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        result.Add(text);
                        break;
                    }
                }
            }
            return result;
        }

        private static TMP_Text FindText(Transform root, params string[] names)
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                foreach (var name in names)
                {
                    if (text.name.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return text;
                    }
                }
            }
            return null;
        }

        private static Image FindImage(Transform root, params string[] names)
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                foreach (var name in names)
                {
                    if (image.name.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return image;
                    }
                }
            }
            return null;
        }

        private void OnDisable()
        {
            if (levelListPanelEvent != null)
            {
                levelListPanelEvent.Unregister(HandlePanelCommand);
            }

            if (btn_CloseBackground != null)
            {
                btn_CloseBackground.onClick.RemoveListener(OnCloseClicked);
            }

            if (btn_Close != null)
            {
                btn_Close.onClick.RemoveListener(OnCloseClicked);
            }

            if (btn_Confirm != null)
            {
                btn_Confirm.onClick.RemoveListener(OnConfirmClicked);
            }

            if (btn_Back != null)
            {
                btn_Back.onClick.RemoveListener(OnBackClicked);
            }

            if (btn_Next != null)
            {
                btn_Next.onClick.RemoveListener(OnNextClicked);
            }

            if (levelButtons != null)
            {
                foreach (var btn in levelButtons)
                {
                    if (btn != null)
                    {
                        btn.onClick.RemoveAllListeners();
                    }
                }
            }
        }

        private void HandlePanelCommand(MenuPanelCommand cmd)
        {
            if (cmd.Action == MenuPanelAction.Open)
            {
                gameObject.SetActive(true);
                transform.SetAsLastSibling();

                var panel = transform.Find("Panel");
                if (panel != null) panel.gameObject.SetActive(true);

                var bg = transform.Find("background");
                if (bg != null) bg.gameObject.SetActive(true);

                if (basePanel == null) basePanel = GetComponent<BasePanel>();
                if (basePanel != null)
                {
                    basePanel.Show();
                }
                else
                {
                    var content = transform.Find("Content");
                    if (content != null) content.gameObject.SetActive(true);
                }
            }
            else if (cmd.Action == MenuPanelAction.Close)
            {
                if (basePanel == null) basePanel = GetComponent<BasePanel>();
                if (basePanel != null)
                {
                    basePanel.Hide(cmd.OnComplete);
                }
                else
                {
                    gameObject.SetActive(false);
                    cmd.OnComplete?.Invoke();
                }
            }
        }

        private void OnLevelClicked(string levelName)
        {
            _pendingSelectedLevel = levelName;

            // Direct selection if confirm button is not present
            if (btn_Confirm == null)
            {
                ApplySelectedLevel(levelName);
            }
        }

        private void OnBackClicked()
        {
            // All configured cards are shown together, so there is no previous page.
            UpdateNavigationButtons();
        }

        private void OnNextClicked()
        {
            // All configured cards are shown together, so there is no next page.
            UpdateNavigationButtons();
        }

        private void UpdateNavigationButtons()
        {
            bool hasMultiplePages = levelButtons != null && levelButtons.Length > CardsPerPage;
            if (btn_Back != null)
            {
                btn_Back.interactable = hasMultiplePages;
            }

            if (btn_Next != null)
            {
                btn_Next.interactable = hasMultiplePages;
            }
        }

        private Button FindButton(params string[] names)
        {
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                foreach (var name in names)
                {
                    if (button.name.Equals(name, System.StringComparison.OrdinalIgnoreCase))
                    {
                        return button;
                    }
                }
            }

            return null;
        }

        private static bool IsLevelCardButton(Button button)
        {
            if (button == null)
            {
                return false;
            }

            Transform current = button.transform;
            while (current != null)
            {
                if (current.name == "Lv_Item" ||
                    current.name.StartsWith("Lv_Item (", System.StringComparison.Ordinal))
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        private void OnConfirmClicked()
        {
            if (!string.IsNullOrEmpty(_pendingSelectedLevel))
            {
                ApplySelectedLevel(_pendingSelectedLevel);
            }
            else
            {
                OnCloseClicked();
            }
        }

        private async void ApplySelectedLevel(string levelName)
        {
            if (lobbyController == null)
            {
                lobbyController = FindAnyObjectByType<LobbyController>(FindObjectsInactive.Include);
            }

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

        public void OnCloseClicked()
        {
            if (basePanel == null) basePanel = GetComponent<BasePanel>();
            if (basePanel != null)
            {
                basePanel.Hide();
            }
            else
            {
                gameObject.SetActive(false);
            }

            if (levelListPanelEvent != null)
            {
                levelListPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close));
            }
        }
    }
}
