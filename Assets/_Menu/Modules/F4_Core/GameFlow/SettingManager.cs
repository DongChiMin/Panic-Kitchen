using UnityEngine;
using PanicKitchen.Core;

namespace PanicKitchen.Menu.Core
{
    public class SettingManager : Singleton<SettingManager>
    {
        public float MusicVolume => AudioManager.Instance?.Current.musicVolume ?? 0.8f;
        public float SfxVolume => AudioManager.Instance?.Current.sfxVolume ?? 1f;

        public void SetMusicVolume(float volume)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMusicVolume(volume);
            }
        }

        public void SetSfxVolume(float volume)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetSfxVolume(volume);
            }
        }

        public void ResetToDefault()
        {
            SetMusicVolume(0.8f);
            SetSfxVolume(1f);
        }

        public void SaveSettings()
        {
            AudioManager.Instance?.SaveSettings();
        }

        public void RevertSettings()
        {
            AudioManager.Instance?.RevertSettings();
        }
    }
}
