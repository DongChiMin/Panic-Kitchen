using System;
using UnityEngine;
namespace PanicKitchen.Menu.Core
{
    [Serializable]
    public sealed class AudioSettings
    {
        [Range(0f, 1f)]
        public float masterVolume = 1f;

        [Range(0f, 1f)]
        public float musicVolume = 0.8f;

        [Range(0f, 1f)]
        public float sfxVolume = 1f;

        public bool muted;

        public AudioSettings Clone()
        {
            return new AudioSettings
            {
                masterVolume = masterVolume,
                musicVolume = musicVolume,
                sfxVolume = sfxVolume,
                muted = muted
            };
        }

        /// <summary>Hệ số chung áp lên mọi nguồn âm: master × (tắt tiếng ? 0 : 1).</summary>
        public float MasterGain => muted ? 0f : masterVolume;
    }

    public sealed class AudioManager : MonoBehaviour
    {
        private const string MasterVolumeKey = "Audio.MasterVolume";
        private const string MusicVolumeKey = "Audio.MusicVolume";
        private const string SfxVolumeKey = "Audio.SFXVolume";
        private const string MutedKey = "Audio.Muted";

        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        public AudioSettings Current { get; private set; }
        public AudioSettings Saved { get; private set; }

        public event Action<float> MasterVolumeChanged;
        public event Action<float> MusicVolumeChanged;
        public event Action<float> SfxVolumeChanged;

        private bool initialized;

        public void Initialize()
        {
            if (initialized)
                return;

            initialized = true;

            LoadSettings();
            ApplyCurrentSettings();
        }

        public void SetMasterVolume(float value)
        {
            EnsureInitialized();
            Current.masterVolume = Mathf.Clamp01(value);
            ApplyCurrentSettings();
            MasterVolumeChanged?.Invoke(Current.masterVolume);
        }

        public void SetMuted(bool muted)
        {
            EnsureInitialized();
            Current.muted = muted;
            ApplyCurrentSettings();
        }

        public void SetMusicVolume(float value)
        {
            EnsureInitialized();
            Current.musicVolume = Mathf.Clamp01(value);
            ApplyMusicVolume();
            MusicVolumeChanged?.Invoke(Current.musicVolume);
        }

        public void SetSfxVolume(float value)
        {
            EnsureInitialized();
            Current.sfxVolume = Mathf.Clamp01(value);
            ApplySfxVolume();
            SfxVolumeChanged?.Invoke(Current.sfxVolume);
        }
        public void SaveSettings()
        {
            EnsureInitialized();
            PlayerPrefs.SetFloat(MasterVolumeKey, Current.masterVolume);
            PlayerPrefs.SetInt(MutedKey, Current.muted ? 1 : 0);
            PlayerPrefs.SetFloat(
                MusicVolumeKey,
                Current.musicVolume
            );
            PlayerPrefs.SetFloat(
                SfxVolumeKey,
                Current.sfxVolume
            );

            PlayerPrefs.Save();
            Saved = Current.Clone();
        }

        public void RevertSettings()
        {
            EnsureInitialized();
            Current = Saved.Clone();
            ApplyCurrentSettings();

            MasterVolumeChanged?.Invoke(Current.masterVolume);
            MusicVolumeChanged?.Invoke(Current.musicVolume);
            SfxVolumeChanged?.Invoke(Current.sfxVolume);
        }

        private void LoadSettings()
        {
            AudioSettings defaults = CreateDefaultSettings();

            Current = new AudioSettings
            {
                masterVolume = PlayerPrefs.GetFloat(
                    MasterVolumeKey,
                    defaults.masterVolume
                ),

                musicVolume = PlayerPrefs.GetFloat(
                    MusicVolumeKey,
                    defaults.musicVolume
                ),

                sfxVolume = PlayerPrefs.GetFloat(
                    SfxVolumeKey,
                    defaults.sfxVolume
                ),

                muted = PlayerPrefs.GetInt(MutedKey, 0) == 1
            };

            Sanitize(Current);
            Saved = Current.Clone();
        }

        private AudioSettings CreateDefaultSettings()
        {
            return new AudioSettings
            {
                masterVolume = 1f,
                musicVolume = 0.8f,
                sfxVolume = 1f
            };
        }

        private void Sanitize(AudioSettings settings)
        {
            settings.masterVolume = Mathf.Clamp01(settings.masterVolume);
            settings.musicVolume = Mathf.Clamp01(
                settings.musicVolume
            );
            settings.sfxVolume = Mathf.Clamp01(
                settings.sfxVolume
            );
        }
        private void ApplyCurrentSettings()
        {
            ApplyMusicVolume();
            ApplySfxVolume();
        }

        private void ApplyMusicVolume()
        {
            if (musicSource == null)
                return;

            musicSource.volume = Current.musicVolume * Current.MasterGain;
        }

        private void ApplySfxVolume()
        {
            if (sfxSource == null)
                return;
            sfxSource.volume = Current.sfxVolume * Current.MasterGain;
        }
        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (musicSource == null || clip == null)
                return;
            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.Play();
        }
        public void StopMusic()
        {
            if (musicSource == null)
                return;

            musicSource.Stop();
        }
        public void PauseMusic()
        {
            if (musicSource == null)
                return;

            musicSource.Pause();
        }

        public void ResumeMusic()
        {
            if (musicSource == null)
                return;

            musicSource.UnPause();
        }
        public void PlaySfx(AudioClip clip)
        {
            if (sfxSource == null || clip == null)
                return;

            sfxSource.PlayOneShot(clip);
        }
        private void EnsureInitialized()
        {
            if (!initialized)
                Initialize();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            // SFX gameplay (PanicKitchen.Feel) dùng chung thanh âm lượng SFX của người chơi
            PanicKitchen.Feel.GameFeelEvents.SfxVolumeProvider = () => Current != null ? Current.sfxVolume * Current.MasterGain : 1f;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
