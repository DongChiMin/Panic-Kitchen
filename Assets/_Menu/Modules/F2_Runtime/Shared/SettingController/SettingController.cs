using System.Collections.Generic;
using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
namespace PanicKitchen.Menu.Runtime
{
    public class SettingController : MonoBehaviour
    {
        [SerializeField] private SettingPanel view;
        [SerializeField] private MenuPanelEvent settingPanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;

        private readonly List<Vector2Int> _resolutions = new();

        private void OnEnable()
        {
            if (view == null) return;

            view.BackBtn.onClick.AddListener(OnBackClicked);
            view.SaveBtn.onClick.AddListener(OnSaveClicked);
            if (view.DefaultBtn != null) view.DefaultBtn.onClick.AddListener(OnDefaultClicked);

            view.MasterSlider.onValueChanged.AddListener(OnMasterChanged);
            view.MusicSlider.onValueChanged.AddListener(OnBgmChanged);
            view.SFXSlider.onValueChanged.AddListener(OnSfxChanged);
            view.MuteToggle.onValueChanged.AddListener(OnMuteChanged);
            view.FpsSelector.OnChanged += OnFpsChanged;
            view.WindowModeSelector.OnChanged += OnWindowModeChanged;
            view.ResolutionSelector.OnChanged += OnResolutionChanged;
            view.ScreenShakeToggle.onValueChanged.AddListener(OnShakeChanged);
            for (int i = 0; i < view.TabButtons.Length; i++)
            {
                int tab = i;
                view.TabButtons[i].onClick.AddListener(() => view.SelectTab(tab));
            }

            BuildOptions();
            RefreshFromSettings();
            view.SelectTab(0);
        }

        private void OnDisable()
        {
            if (view == null) return;

            view.BackBtn.onClick.RemoveListener(OnBackClicked);
            view.SaveBtn.onClick.RemoveListener(OnSaveClicked);
            if (view.DefaultBtn != null) view.DefaultBtn.onClick.RemoveListener(OnDefaultClicked);

            view.MasterSlider.onValueChanged.RemoveListener(OnMasterChanged);
            view.MusicSlider.onValueChanged.RemoveListener(OnBgmChanged);
            view.SFXSlider.onValueChanged.RemoveListener(OnSfxChanged);
            view.MuteToggle.onValueChanged.RemoveListener(OnMuteChanged);
            view.FpsSelector.OnChanged -= OnFpsChanged;
            view.WindowModeSelector.OnChanged -= OnWindowModeChanged;
            view.ResolutionSelector.OnChanged -= OnResolutionChanged;
            view.ScreenShakeToggle.onValueChanged.RemoveListener(OnShakeChanged);
            foreach (var tab in view.TabButtons) tab.onClick.RemoveAllListeners();
        }

        public void OnBackClicked()
        {
            SettingManager.Instance?.RevertSettings();

            settingPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }

        public void OnSaveClicked()
        {
            SettingManager.Instance?.SaveSettings();
            DongChiMin.Shared.ToastData.Success("Settings saved");

            settingPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }

        public void OnDefaultClicked()
        {
            if (SettingManager.Instance == null) return;
            SettingManager.Instance.ResetToDefault();
            RefreshFromSettings();
        }

        private void BuildOptions()
        {
            var fps = new List<string>();
            foreach (int value in SettingManager.FpsOptions) fps.Add(value == 0 ? "Unlimited" : $"{value} FPS");
            view.FpsSelector.SetOptions(fps, 1);
            view.WindowModeSelector.SetOptions(new[] { "Fullscreen", "Windowed" }, 0);

            _resolutions.Clear();
            var labels = new List<string>();
            foreach (var res in Screen.resolutions)
            {
                var size = new Vector2Int(res.width, res.height);
                if (_resolutions.Contains(size)) continue;
                _resolutions.Add(size);
                labels.Add($"{size.x} x {size.y}");
            }
            if (_resolutions.Count == 0)
            {
                _resolutions.Add(new Vector2Int(Screen.width, Screen.height));
                labels.Add($"{Screen.width} x {Screen.height}");
            }
            view.ResolutionSelector.SetOptions(labels, 0);
        }

        private void RefreshFromSettings()
        {
            var settings = SettingManager.Instance;
            if (settings == null) return;

            view.MasterSlider.SetValueWithoutNotify(settings.MasterVolume);
            view.MusicSlider.SetValueWithoutNotify(settings.MusicVolume);
            view.SFXSlider.SetValueWithoutNotify(settings.SfxVolume);
            view.MuteToggle.SetIsOnWithoutNotify(settings.Muted);
            view.ScreenShakeToggle.SetIsOnWithoutNotify(settings.ScreenShake);
            view.FpsSelector.SetIndexWithoutNotify(System.Array.IndexOf(SettingManager.FpsOptions, settings.FpsLimit));
            view.WindowModeSelector.SetIndexWithoutNotify(settings.Fullscreen ? 0 : 1);
            int resIndex = _resolutions.IndexOf(settings.Resolution);
            view.ResolutionSelector.SetIndexWithoutNotify(resIndex >= 0 ? resIndex : _resolutions.Count - 1);
        }

        private void OnMasterChanged(float value) => SettingManager.Instance?.SetMasterVolume(value);
        public void OnBgmChanged(float value) => SettingManager.Instance?.SetMusicVolume(value);
        public void OnSfxChanged(float value) => SettingManager.Instance?.SetSfxVolume(value);
        private void OnMuteChanged(bool muted) => SettingManager.Instance?.SetMuted(muted);
        private void OnShakeChanged(bool on) => SettingManager.Instance?.SetScreenShake(on);
        private void OnFpsChanged(int index) => SettingManager.Instance?.SetFpsLimit(SettingManager.FpsOptions[index]);
        private void OnWindowModeChanged(int index) => SettingManager.Instance?.SetFullscreen(index == 0);

        private void OnResolutionChanged(int index)
        {
            var size = _resolutions[index];
            SettingManager.Instance?.SetResolution(size.x, size.y);
        }
    }
}
