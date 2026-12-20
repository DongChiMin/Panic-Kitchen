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
        private float _musicGain = 1f; // hệ số riêng của bài đang phát (MusicEntry.volume)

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

            musicSource.volume = Current.musicVolume * Current.MasterGain * _musicGain;
        }

        private void ApplySfxVolume()
        {
            if (sfxSource == null)
                return;
            sfxSource.volume = Current.sfxVolume * Current.MasterGain;
        }
        /// <summary>Clip nhạc đang phát (null nếu không phát) — để chuyển cue mà cùng bài thì không phát lại từ đầu.</summary>
        public AudioClip CurrentMusicClip => musicSource != null && musicSource.isPlaying ? musicSource.clip : null;

        private Coroutine _loopAfterRoutine;
        private bool _musicPaused;

        /// <param name="loopAfter">Có giá trị: phát clip trước (không lặp) xong thì chuyển sang clip này và lặp.</param>
        public void PlayMusic(AudioClip clip, bool loop = true, float gain = 1f, AudioClip loopAfter = null)
        {
            if (musicSource == null || clip == null)
                return;
            EnsureInitialized();
            CancelLoopAfter();
            _musicPaused = false;
            _musicGain = Mathf.Clamp01(gain);
            ApplyMusicVolume();
            musicSource.pitch = 1f;
            musicSource.clip = clip;
            musicSource.loop = loop && loopAfter == null;
            musicSource.Play();
            if (loopAfter != null) _loopAfterRoutine = StartCoroutine(LoopAfter(clip, loopAfter));
        }

        private System.Collections.IEnumerator LoopAfter(AudioClip intro, AudioClip loopClip)
        {
            // Chờ intro phát hết (đứng yên khi đang pause), rồi chuyển sang clip lặp
            while (musicSource != null && musicSource.clip == intro && (musicSource.isPlaying || _musicPaused))
                yield return null;
            _loopAfterRoutine = null;
            if (musicSource == null || musicSource.clip != intro) yield break;
            musicSource.clip = loopClip;
            musicSource.loop = true;
            musicSource.Play();
        }

        private void CancelLoopAfter()
        {
            if (_loopAfterRoutine == null) return;
            StopCoroutine(_loopAfterRoutine);
            _loopAfterRoutine = null;
        }

        public void StopMusic()
        {
            if (musicSource == null)
                return;

            CancelLoopAfter();
            _musicPaused = false;
            musicSource.Stop();
        }
        public void PauseMusic()
        {
            if (musicSource == null)
                return;

            _musicPaused = true;
            musicSource.Pause();
        }

        public void ResumeMusic()
        {
            if (musicSource == null)
                return;

            _musicPaused = false;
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

            // Gán mixer group (Music / SFX) cho 2 source có sẵn từ Resources/UiSfxLibrary
            var library = Resources.Load<UiSfxLibrary>("UiSfxLibrary");
            if (library != null)
            {
                if (musicSource != null) musicSource.outputAudioMixerGroup = library.musicGroup;
                if (sfxSource != null) sfxSource.outputAudioMixerGroup = library.sfxGroup;
            }
        }

        private void OnEnable()
        {
            PanicKitchen.Feel.GameFeelEvents.Raised += HandleFeelEvent;
        }

        private void OnDisable()
        {
            PanicKitchen.Feel.GameFeelEvents.Raised -= HandleFeelEvent;
        }

        // Nhạc gấp: cuối giờ vẫn nhạc nền nhưng tăng pitch nhẹ (nhạc nhanh hơn một chút)
        private const float UrgentMusicPitch = 1.12f;

        private void HandleFeelEvent(PanicKitchen.Feel.FeelEvent feelEvent, Vector3 position, int sourceId)
        {
            if (musicSource == null) return;
            if (feelEvent == PanicKitchen.Feel.FeelEvent.LevelEnding) musicSource.pitch = UrgentMusicPitch;
            else if (feelEvent == PanicKitchen.Feel.FeelEvent.TimeUp) musicSource.pitch = 1f;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
