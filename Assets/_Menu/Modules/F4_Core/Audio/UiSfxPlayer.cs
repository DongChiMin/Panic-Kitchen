using System.Collections.Generic;
using DongChiMin.Shared;
using PanicKitchen.Feel;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Core
{
    /// <summary>
    /// Phát âm thanh UI (2D). Tự dựng khi game chạy (DontDestroyOnLoad), không cần đặt vào scene:
    /// lắng nghe <see cref="UiSfxEvents"/> + ToastData và tự gắn <see cref="UiButtonSound"/> cho mọi Button.
    /// Âm lượng theo thanh SFX của người chơi.
    /// </summary>
    public sealed class UiSfxPlayer : MonoBehaviour
    {
        private const string LibraryResourcePath = "UiSfxLibrary";
        private const int PoolSize = 6;
        private const float ScanInterval = 0.1f; // thẻ người chơi/nút sinh động: gắn tiếng sớm để bấm ngay không bị lọt
        private const float MinRepeatSeconds = 0.04f;

        private static UiSfxPlayer _instance;

        private UiSfxLibrary _library;
        private AudioSource[] _sources;
        private int _next;
        private float _scanTimer;
        private readonly Dictionary<UiSfx, float> _lastPlayed = new Dictionary<UiSfx, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (_instance != null) return;
            var library = Resources.Load<UiSfxLibrary>(LibraryResourcePath);
            if (library == null) return;

            var go = new GameObject("UiSfxPlayer");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<UiSfxPlayer>();
            _instance._library = library;
            go.AddComponent<MusicDirector>().Init(library);
        }

        private void Awake()
        {
            _sources = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                _sources[i] = source;
            }
        }

        private void OnEnable()
        {
            UiSfxEvents.Requested += Play;
            ToastData.OnToast += HandleToast;
            ConfirmData.OnAsk += HandleConfirm;
            BasePanel.AnyShown += HandlePanelShown;
            BasePanel.AnyHidden += HandlePanelHidden;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            UiSfxEvents.Requested -= Play;
            ToastData.OnToast -= HandleToast;
            ConfirmData.OnAsk -= HandleConfirm;
            BasePanel.AnyShown -= HandlePanelShown;
            BasePanel.AnyHidden -= HandlePanelHidden;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        // Panel Show/Hide lúc vừa vào scene là khởi tạo UI, không phải người dùng mở → bỏ qua
        private const float PanelQuietSeconds = 0.8f;
        private float _sceneLoadedAt;

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => _sceneLoadedAt = Time.unscaledTime;

        private bool PanelSoundAllowed(BasePanel panel) =>
            panel.PlaysUiSound && Time.unscaledTime - _sceneLoadedAt > PanelQuietSeconds;

        private void HandlePanelShown(BasePanel panel) { if (PanelSoundAllowed(panel)) UiSfxEvents.Play(UiSfx.PanelOpen); }
        private void HandlePanelHidden(BasePanel panel) { if (PanelSoundAllowed(panel)) UiSfxEvents.Play(UiSfx.PanelClose); }
        private void HandleConfirm(string title, string message, string confirmLabel, System.Action onConfirm) => UiSfxEvents.Play(UiSfx.PanelOpen);

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            _scanTimer -= Time.unscaledDeltaTime;
            if (_scanTimer > 0f) return;
            _scanTimer = ScanInterval;
            AttachToButtons();
        }

        private static void AttachToButtons()
        {
            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (button.GetComponent<UiButtonSound>() == null) button.gameObject.AddComponent<UiButtonSound>();
            }
        }

        private static void HandleToast(string message, ToastType type)
        {
            if (ToastData.SuppressSound) return;
            if (type == ToastType.Success) UiSfxEvents.Play(UiSfx.ToastSuccess);
            else if (type == ToastType.Error) UiSfxEvents.Play(UiSfx.ToastError);
        }

        private void Play(UiSfx id)
        {
            UiSfxEntry entry = _library != null ? _library.Get(id) : null;
            if (entry == null || entry.clips == null || entry.clips.Length == 0) return;

            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out float last) && now - last < MinRepeatSeconds) return;
            _lastPlayed[id] = now;

            AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
            if (clip == null) return;

            AudioSource source = _sources[_next];
            _next = (_next + 1) % _sources.Length;
            source.outputAudioMixerGroup = _library.uiGroup;
            source.pitch = Random.Range(entry.pitchRange.x, entry.pitchRange.y);

            AudioManager manager = AudioManager.Instance;
            float master = manager != null && manager.Current != null ? manager.Current.sfxVolume * manager.Current.MasterGain : 1f;
            float volume = Mathf.Clamp01(entry.volume * master);
            source.PlayOneShot(clip, volume);
            // clip gốc quá nhỏ: phát chồng thêm (mỗi lớp ≈ +3–6dB) bằng source kế tiếp
            for (int layer = 1; layer < entry.layers; layer++)
            {
                AudioSource extra = _sources[_next];
                _next = (_next + 1) % _sources.Length;
                extra.outputAudioMixerGroup = _library.uiGroup;
                extra.pitch = source.pitch;
                extra.PlayOneShot(clip, volume);
            }
        }
    }
}
