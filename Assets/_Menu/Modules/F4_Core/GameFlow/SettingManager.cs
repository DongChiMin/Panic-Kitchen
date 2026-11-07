using System;
using UnityEngine;
using PanicKitchen.Core;

namespace PanicKitchen.Menu.Core
{
    /// <summary>Giá trị cài đặt hiển thị + gameplay (âm thanh nằm trong AudioManager).</summary>
    [Serializable]
    public sealed class DisplayGameplaySettings
    {
        public int fpsLimit = 60;
        public bool fullscreen = true;
        public int width;
        public int height;
        public bool screenShake = true;

        public DisplayGameplaySettings Clone() => (DisplayGameplaySettings)MemberwiseClone();
    }

    public class SettingManager : Singleton<SettingManager>
    {
        private const string FpsKey = "Display.FpsLimit";
        private const string FullscreenKey = "Display.Fullscreen";
        private const string WidthKey = "Display.Width";
        private const string HeightKey = "Display.Height";
        private const string ShakeKey = "Gameplay.ScreenShake";

        /// <summary>0 = không giới hạn.</summary>
        public static readonly int[] FpsOptions = { 30, 60, 120, 0 };

        private DisplayGameplaySettings _current;
        private DisplayGameplaySettings _saved;

        public float MasterVolume => AudioManager.Instance?.Current.masterVolume ?? 1f;
        public bool Muted => AudioManager.Instance?.Current.muted ?? false;
        public float MusicVolume => AudioManager.Instance?.Current.musicVolume ?? 0.8f;
        public float SfxVolume => AudioManager.Instance?.Current.sfxVolume ?? 1f;
        public int FpsLimit => Current.fpsLimit;
        public bool Fullscreen => Current.fullscreen;
        public Vector2Int Resolution => new(Current.width, Current.height);
        public bool ScreenShake => Current.screenShake;

        private DisplayGameplaySettings Current
        {
            get { if (_current == null) Load(); return _current; }
        }

        protected override void Awake()
        {
            base.Awake();
            PanicKitchen.Feel.GameFeelEvents.ScreenShakeProvider = () => Current.screenShake;
        }

        private void Start() => ApplyDisplay();

        public void SetMasterVolume(float volume) => AudioManager.Instance?.SetMasterVolume(volume);
        public void SetMuted(bool muted) => AudioManager.Instance?.SetMuted(muted);
        public void SetMusicVolume(float volume) => AudioManager.Instance?.SetMusicVolume(volume);
        public void SetSfxVolume(float volume) => AudioManager.Instance?.SetSfxVolume(volume);

        public void SetFpsLimit(int fps) { Current.fpsLimit = fps; ApplyDisplay(); }
        public void SetFullscreen(bool fullscreen) { Current.fullscreen = fullscreen; ApplyDisplay(); }
        public void SetResolution(int width, int height) { Current.width = width; Current.height = height; ApplyDisplay(); }
        public void SetScreenShake(bool enabled) => Current.screenShake = enabled;

        public void ResetToDefault()
        {
            SetMasterVolume(1f);
            SetMuted(false);
            SetMusicVolume(0.8f);
            SetSfxVolume(1f);
            var defaults = new DisplayGameplaySettings();
            defaults.width = Screen.currentResolution.width;
            defaults.height = Screen.currentResolution.height;
            _current = defaults;
            ApplyDisplay();
        }

        public void SaveSettings()
        {
            AudioManager.Instance?.SaveSettings();
            PlayerPrefs.SetInt(FpsKey, Current.fpsLimit);
            PlayerPrefs.SetInt(FullscreenKey, Current.fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(WidthKey, Current.width);
            PlayerPrefs.SetInt(HeightKey, Current.height);
            PlayerPrefs.SetInt(ShakeKey, Current.screenShake ? 1 : 0);
            PlayerPrefs.Save();
            _saved = Current.Clone();
        }

        public void RevertSettings()
        {
            AudioManager.Instance?.RevertSettings();
            if (_saved == null) return;
            _current = _saved.Clone();
            ApplyDisplay();
        }

        private void Load()
        {
            _current = new DisplayGameplaySettings
            {
                fpsLimit = PlayerPrefs.GetInt(FpsKey, 60),
                fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1,
                width = PlayerPrefs.GetInt(WidthKey, Screen.width),
                height = PlayerPrefs.GetInt(HeightKey, Screen.height),
                screenShake = PlayerPrefs.GetInt(ShakeKey, 1) == 1
            };
            _saved = _current.Clone();
        }

        private void ApplyDisplay()
        {
            // targetFrameRate chỉ có tác dụng khi VSync tắt.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Current.fpsLimit > 0 ? Current.fpsLimit : -1;
            if (Current.width > 0 && Current.height > 0)
                Screen.SetResolution(Current.width, Current.height,
                    Current.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
