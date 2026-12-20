using System;
using System.Collections.Generic;
using DongChiMin.Shared.Cheats;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Cheats
{
    /// <summary>
    /// Giao diện cheat panel: dựng tab/nút từ <see cref="CheatRegistry"/> bằng các template trong prefab
    /// (Resources/CheatPanel, dựng bởi menu PanicKitchen/Cheats/Build Panel Prefab).
    /// Không chứa logic cheat — thêm cheat mới ở nơi đăng ký vào CheatRegistry.
    /// </summary>
    public sealed class CheatPanelView : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private RectTransform tabContainer;
        [SerializeField] private RectTransform contentContainer;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private Button tabTemplate;
        [SerializeField] private Button buttonTemplate;
        [SerializeField] private TMP_Text labelTemplate;

        private static readonly Color TabOn = new Color(0.25f, 0.55f, 0.95f, 1f);
        private static readonly Color TabOff = new Color(1f, 1f, 1f, 0.15f);
        private static readonly Color ToggleOn = new Color(0.3f, 0.8f, 0.4f, 1f);

        private readonly List<Button> _tabButtons = new List<Button>();
        private readonly List<Action> _updaters = new List<Action>();
        private int _builtVersion = -1;
        private int _selectedTab;

        public bool IsOpen => panel.gameObject.activeSelf;

        private void Awake()
        {
            tabTemplate.gameObject.SetActive(false);
            buttonTemplate.gameObject.SetActive(false);
            labelTemplate.gameObject.SetActive(false);
            closeButton.onClick.AddListener(() => SetOpen(false));
            panel.gameObject.SetActive(false);
        }

        public void SetOpen(bool open)
        {
            panel.gameObject.SetActive(open);
            if (open) Rebuild();
        }

        public void Toggle() => SetOpen(!IsOpen);

        private void Update()
        {
            if (!IsOpen) return;
            if (_builtVersion != CheatRegistry.Version) Rebuild();
            foreach (var updater in _updaters) updater();
        }

        private void Rebuild()
        {
            _builtVersion = CheatRegistry.Version;
            foreach (var button in _tabButtons) Destroy(button.gameObject);
            _tabButtons.Clear();

            var tabs = CheatRegistry.Tabs;
            _selectedTab = Mathf.Clamp(_selectedTab, 0, Mathf.Max(0, tabs.Count - 1));
            for (int i = 0; i < tabs.Count; i++)
            {
                int index = i;
                var button = Instantiate(tabTemplate, tabContainer);
                button.gameObject.SetActive(true);
                button.GetComponentInChildren<TMP_Text>().text = tabs[i].Name;
                button.onClick.AddListener(() => { _selectedTab = index; BuildContent(); });
                _tabButtons.Add(button);
            }
            BuildContent();
        }

        private void BuildContent()
        {
            for (int i = contentContainer.childCount - 1; i >= 0; i--)
                Destroy(contentContainer.GetChild(i).gameObject);
            _updaters.Clear();

            for (int i = 0; i < _tabButtons.Count; i++)
                _tabButtons[i].targetGraphic.color = i == _selectedTab ? TabOn : TabOff;

            var tabs = CheatRegistry.Tabs;
            if (_selectedTab >= tabs.Count) return;
            foreach (var entry in tabs[_selectedTab].Entries) CreateEntry(entry);
            if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f;
        }

        private void CreateEntry(CheatEntry entry)
        {
            if (entry.Kind == CheatEntryKind.Label)
            {
                var label = Instantiate(labelTemplate, contentContainer);
                label.gameObject.SetActive(true);
                _updaters.Add(() => label.text = entry.DynamicLabel != null ? entry.DynamicLabel() : entry.Label);
                return;
            }

            var button = Instantiate(buttonTemplate, contentContainer);
            button.gameObject.SetActive(true);
            var text = button.GetComponentInChildren<TMP_Text>();
            var background = (Image)button.targetGraphic;
            Color normal = background.color;

            if (entry.Kind == CheatEntryKind.Button)
            {
                text.text = entry.Label;
                button.onClick.AddListener(() => entry.OnClick?.Invoke());
                _updaters.Add(() => button.interactable = entry.IsEnabled == null || entry.IsEnabled());
            }
            else
            {
                button.onClick.AddListener(() => entry.SetState?.Invoke(!entry.GetState()));
                _updaters.Add(() =>
                {
                    bool on = entry.GetState();
                    text.text = $"{entry.Label}: {(on ? "ON" : "OFF")}";
                    background.color = on ? ToggleOn : normal;
                    button.interactable = entry.IsEnabled == null || entry.IsEnabled();
                });
            }
        }
    }
}
