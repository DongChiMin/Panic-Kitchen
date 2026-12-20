using System.Collections.Generic;
using DG.Tweening;
using PanicKitchen.Feel;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PanicKitchen.Gameplay.Feel
{
    /// <summary>
    /// Lắng nghe <see cref="GameFeelEvents"/> + vài event có sẵn của OrderManager rồi phát SFX/VFX theo
    /// <see cref="GameFeelConfigSO"/> (Resources/GameFeelConfig). Chỉ trình diễn, chạy cục bộ từng máy,
    /// không NetworkBehaviour, không sửa scene (tự tạo khi vào scene Gameplay).
    /// </summary>
    public class GameFeelDirector : MonoBehaviour
    {
        private const string GameplaySceneName = "Gameplay";
        private const string ConfigResourcePath = "GameFeelConfig";
        private const int AudioPoolSize = 12;

        private sealed class LoopState
        {
            public FeelCue Cue;
            public Vector3 Position;
            public float NextTime;
            public float EndTime;
            public int SourceId;
        }

        private sealed class WalkState
        {
            public Vector3 LastPosition;
            public float StepTimer;
            public float PuffTimer;
        }

        private static GameFeelDirector _instance;

        private GameFeelConfigSO _config;
        private AudioSource[] _sources;
        private int _nextSource;
        private readonly List<LoopState> _loops = new List<LoopState>();
        private readonly Dictionary<PlayerInputNetworkAdapter, WalkState> _walkers = new Dictionary<PlayerInputNetworkAdapter, WalkState>();
        private readonly List<PlayerInputNetworkAdapter> _removeBuffer = new List<PlayerInputNetworkAdapter>();
        private float _refreshPlayersTimer;
        private OrderManager _subscribedOrders;
        private Camera _camera;

        #region Bootstrap
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateForCurrentScene()
        {
            TryCreate(SceneManager.GetActiveScene());
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryCreate(scene);
        }

        private static void TryCreate(Scene scene)
        {
            if (scene.name != GameplaySceneName) return;

            // Nạp lại chính scene Gameplay (Retry / Next / đổi level): director của lần chơi trước chưa kịp bị hủy
            // lúc sceneLoaded bắn ra → bỏ nó đi (tắt trước để ngừng nghe event ngay) rồi tạo bản mới cho scene mới.
            if (_instance != null)
            {
                if (_instance.gameObject.scene == scene) return;
                _instance.enabled = false;
                Destroy(_instance.gameObject);
                _instance = null;
            }

            var go = new GameObject("GameFeelDirector");
            SceneManager.MoveGameObjectToScene(go, scene);
            _instance = go.AddComponent<GameFeelDirector>();
        }
        #endregion

        private void Awake()
        {
            _config = Resources.Load<GameFeelConfigSO>(ConfigResourcePath);
            _sources = new AudioSource[AudioPoolSize];
            for (int i = 0; i < AudioPoolSize; i++)
            {
                // Mỗi source một GameObject con để đặt được vị trí riêng (âm 3D của trạm)
                var child = new GameObject("FeelSource" + i);
                child.transform.SetParent(transform, false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = _config != null ? _config.spatialMinDistance : 12f;
                source.maxDistance = _config != null ? _config.spatialMaxDistance : 45f;
                if (_config != null) source.outputAudioMixerGroup = _config.sfxGroup;
                _sources[i] = source;
            }

            StartAmbience();
        }

        private AudioSource _ambienceSource;

        private void StartAmbience()
        {
            if (_config == null || _config.ambienceClips == null || _config.ambienceClips.Length == 0) return;

            var child = new GameObject("Ambience");
            child.transform.SetParent(transform, false);
            _ambienceSource = child.AddComponent<AudioSource>();
            _ambienceSource.playOnAwake = false;
            _ambienceSource.loop = true;
            _ambienceSource.spatialBlend = 0f;
            _ambienceSource.outputAudioMixerGroup = _config.ambienceGroup;
            _ambienceSource.clip = _config.ambienceClips[Random.Range(0, _config.ambienceClips.Length)];
            RefreshAmbienceVolume();
            _ambienceSource.Play();
        }

        private void RefreshAmbienceVolume()
        {
            if (_ambienceSource == null) return;
            float master = GameFeelEvents.SfxVolumeProvider != null ? GameFeelEvents.SfxVolumeProvider() : 1f;
            _ambienceSource.volume = Mathf.Clamp01(_config.ambienceVolume * master);
        }

        private void OnEnable()
        {
            GameFeelEvents.Raised += HandleRaised;
        }

        private void OnDisable()
        {
            GameFeelEvents.Raised -= HandleRaised;
            UnsubscribeOrders();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            if (_config == null) return;

            TrySubscribeOrders();
            RefreshAmbienceVolume();
            UpdateLoops();
            UpdateWalkers();
        }

        #region Events
        private void HandleRaised(FeelEvent feelEvent, Vector3 position, int sourceId)
        {
            if (_config == null) return;

            // Ngừng các hiệu ứng lặp tương ứng trước
            for (int i = _loops.Count - 1; i >= 0; i--)
            {
                LoopState loop = _loops[i];
                if (loop.Cue.repeatUntilStop && loop.Cue.stopTrigger == feelEvent && loop.SourceId == sourceId)
                    _loops.RemoveAt(i);
            }

            foreach (FeelCue cue in _config.cues)
            {
                if (cue.trigger != feelEvent) continue;

                Play(cue, position, sourceId);

                if (cue.repeatUntilStop)
                {
                    _loops.Add(new LoopState
                    {
                        Cue = cue,
                        Position = position,
                        SourceId = sourceId,
                        NextTime = Time.unscaledTime + cue.repeatInterval,
                        EndTime = Time.unscaledTime + Mathf.Max(0.5f, cue.maxLoopSeconds)
                    });
                }
            }
        }

        private void UpdateLoops()
        {
            // timeScale = 0 (pause) → ngừng phát tiếp
            if (Time.timeScale <= 0f) return;

            for (int i = _loops.Count - 1; i >= 0; i--)
            {
                LoopState loop = _loops[i];
                if (Time.unscaledTime >= loop.EndTime)
                {
                    _loops.RemoveAt(i);
                    continue;
                }

                if (Time.unscaledTime < loop.NextTime) continue;
                loop.NextTime = Time.unscaledTime + loop.Cue.repeatInterval;
                Play(loop.Cue, loop.Position, loop.SourceId);
            }
        }

        private void Play(FeelCue cue, Vector3 position, int sourceId)
        {
            if (cue.clips != null && cue.clips.Length > 0)
            {
                int index = cue.clipBySourceId ? Mathf.Abs(sourceId) % cue.clips.Length : Random.Range(0, cue.clips.Length);
                PlayClip(cue.clips[index], cue.volume, cue.pitchRange, cue.spatial ? position : (Vector3?)null);
            }

            if (cue.vfxPrefab != null) SpawnVfx(cue.vfxPrefab, position + cue.vfxOffset, cue.vfxLifetime);
        }

        private void PlayClip(AudioClip clip, float volume, Vector2 pitchRange, Vector3? worldPosition = null)
        {
            if (clip == null) return;

            AudioSource source = _sources[_nextSource];
            _nextSource = (_nextSource + 1) % _sources.Length;

            source.spatialBlend = worldPosition.HasValue ? 1f : 0f;
            if (worldPosition.HasValue) source.transform.position = worldPosition.Value;

            float master = GameFeelEvents.SfxVolumeProvider != null ? GameFeelEvents.SfxVolumeProvider() : 1f;
            source.pitch = Random.Range(pitchRange.x, pitchRange.y);
            source.PlayOneShot(clip, Mathf.Clamp01(volume * master));
        }

        private static void SpawnVfx(GameObject prefab, Vector3 position, float lifetime)
        {
            GameObject vfx = Instantiate(prefab, position, Quaternion.identity);
            Destroy(vfx, Mathf.Max(0.2f, lifetime));
        }
        #endregion

        #region Orders (event có sẵn của OrderManager)
        private void TrySubscribeOrders()
        {
            if (_subscribedOrders != null || OrderManager.Instance == null) return;

            _subscribedOrders = OrderManager.Instance;
            _subscribedOrders.OnOrderSpawned += HandleOrderSpawned;
            _subscribedOrders.OnCorrectOrderDelivered += HandleOrderDelivered;
            _subscribedOrders.OnWrongOrderDelivered += HandleOrderWrong;
            _subscribedOrders.OnOrderExpired += HandleOrderExpired;
        }

        private void UnsubscribeOrders()
        {
            if (_subscribedOrders == null) return;

            _subscribedOrders.OnOrderSpawned -= HandleOrderSpawned;
            _subscribedOrders.OnCorrectOrderDelivered -= HandleOrderDelivered;
            _subscribedOrders.OnWrongOrderDelivered -= HandleOrderWrong;
            _subscribedOrders.OnOrderExpired -= HandleOrderExpired;
            _subscribedOrders = null;
        }

        private void HandleOrderSpawned(DishSO dish) => HandleRaised(FeelEvent.OrderSpawned, DeliveryPosition(), 0);
        private void HandleOrderDelivered(DishSO dish) => HandleRaised(FeelEvent.OrderDelivered, DeliveryPosition(), 0);
        private void HandleOrderWrong()
        {
            HandleRaised(FeelEvent.OrderWrong, DeliveryPosition(), 0);
            ShakeCamera(0.12f);
        }
        private void HandleOrderExpired(DishSO dish)
        {
            HandleRaised(FeelEvent.OrderExpired, DeliveryPosition(), 0);
            ShakeCamera(0.18f);
        }

        private void ShakeCamera(float strength)
        {
            if (GameFeelEvents.ScreenShakeProvider != null && !GameFeelEvents.ScreenShakeProvider()) return;
            if (_camera == null) _camera = FindFirstObjectByType<Camera>();
            if (_camera == null) return;

            _camera.transform.DOComplete();
            _camera.transform.DOShakePosition(0.3f, strength, 22, 90f, false, true).SetUpdate(true).SetLink(_camera.gameObject);
        }

        private static Vector3 DeliveryPosition()
        {
            DeliveryCounterNetworkAdapter counter = DeliveryCounterNetworkAdapter.Instance;
            return counter != null ? counter.transform.position : Vector3.zero;
        }
        #endregion

        #region Player footsteps + dust
        private void UpdateWalkers()
        {
            _refreshPlayersTimer -= Time.unscaledDeltaTime;
            if (_refreshPlayersTimer <= 0f)
            {
                _refreshPlayersTimer = 1f;
                RefreshPlayers();
            }

            if (Time.timeScale <= 0f) return;

            float dt = Time.deltaTime;
            foreach (KeyValuePair<PlayerInputNetworkAdapter, WalkState> pair in _walkers)
            {
                PlayerInputNetworkAdapter player = pair.Key;
                WalkState state = pair.Value;
                if (player == null) continue;

                Vector3 position = player.transform.position;
                float speed = dt > 0f ? (position - state.LastPosition).magnitude / dt : 0f;
                state.LastPosition = position;

                if (speed < _config.minRunSpeed)
                {
                    state.StepTimer = 0f;
                    state.PuffTimer = 0f;
                    continue;
                }

                state.StepTimer -= dt;
                if (state.StepTimer <= 0f)
                {
                    state.StepTimer = _config.footstepInterval;
                    if (_config.footsteps != null && _config.footsteps.Length > 0)
                        PlayClip(_config.footsteps[Random.Range(0, _config.footsteps.Length)], _config.footstepVolume, new Vector2(0.92f, 1.08f));
                }

                state.PuffTimer -= dt;
                if (state.PuffTimer <= 0f)
                {
                    state.PuffTimer = _config.runPuffInterval;
                    if (_config.runPuffPrefab != null) SpawnVfx(_config.runPuffPrefab, position + Vector3.up * 0.05f, 1.2f);
                }
            }
        }

        private void RefreshPlayers()
        {
            PlayerInputNetworkAdapter[] players = FindObjectsByType<PlayerInputNetworkAdapter>(FindObjectsSortMode.None);
            foreach (PlayerInputNetworkAdapter player in players)
            {
                if (player == null || !player.IsSpawned || _walkers.ContainsKey(player)) continue;
                _walkers[player] = new WalkState { LastPosition = player.transform.position };
            }

            _removeBuffer.Clear();
            foreach (PlayerInputNetworkAdapter tracked in _walkers.Keys)
            {
                if (tracked == null || !tracked.IsSpawned) _removeBuffer.Add(tracked);
            }
            foreach (PlayerInputNetworkAdapter gone in _removeBuffer) _walkers.Remove(gone);
        }
        #endregion
    }
}
