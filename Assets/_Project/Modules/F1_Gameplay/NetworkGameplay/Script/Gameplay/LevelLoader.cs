// Thuộc Assembly: PanicKitchen.Network.Gameplay
using System;
using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Load layout map của level đang chọn khi vào scene Gameplay.
    ///
    /// Chỉ server instantiate levelPrefab (phần visual tĩnh + các LevelAnchor) rồi spawn station
    /// tại từng anchor; client không tự instantiate để tránh 2 bên lệch layout.
    ///
    /// Station được spawn từ PREFAB GỐC đã đăng ký trong DefaultNetworkPrefabs.asset, không phải
    /// từ instance đặt sẵn trong layout — nhờ vậy hash gửi cho client luôn khớp prefab list.
    /// Lý do chi tiết: xem <see cref="LevelAnchor"/>.
    ///
    /// THỜI ĐIỂM SPAWN — không được đổi về OnNetworkSpawn:
    /// LevelLoader là in-scene object của scene Gameplay, nên OnNetworkSpawn chạy NGAY KHI scene
    /// của host vừa load xong — lúc này client vẫn đang async load scene Gameplay. Spawn station ở
    /// đó thì CreateObjectMessage tới client trước khi scene sẵn sàng, và vì NGO chỉ defer object
    /// khi có scene event (Load/Synchronize) đang chờ, client sẽ instantiate station vào scene cũ
    /// (MainMenu) rồi scene bị unload → "[Invalid Destroy] ... on a non-host client" + station biến mất.
    /// Vì vậy chờ NetworkSceneManager.OnLoadEventCompleted (mọi client đã load xong scene) rồi mới spawn.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class LevelLoader : NetworkBehaviour
    {
        [Tooltip("Level dùng khi không có session (debug flow NetworkRolePanel).")]
        [SerializeField] private LevelSO _fallbackLevel;

        [Tooltip("Giai đoạn chuyển đổi: vẫn spawn NetworkObject đặt sẵn trong layout nếu level prefab chưa convert sang LevelAnchor. Tắt sau khi convert xong toàn bộ level prefab.")]
        [SerializeField] private bool _allowLegacyLayoutObjects = true;

        [Tooltip("Giây chờ scene load event trước khi log lỗi (không tự spawn để tránh race với client).")]
        [SerializeField] private float _loadEventTimeout = 15f;

        private LevelSO _level;
        private bool _layoutSpawned;
        private bool _subscribed;

        private GameObject _spawnedLayout;
        private readonly List<NetworkObject> _spawnedStations = new List<NetworkObject>();

        /// <summary>
        /// Server: layout + station của level hiện tại đã spawn xong chưa. Vì station spawn sau
        /// LoadEventCompleted nên code cần collider của station (đặt người chơi, sinh item...) phải chờ cờ này.
        /// </summary>
        public static bool IsCurrentLevelReady { get; private set; }

        private static readonly PlayerSpawnPoint[] _playerSpawns = new PlayerSpawnPoint[PlayerSpawnPoint.MaxPoints];

        /// <summary>
        /// Server: vị trí xuất hiện thứ <paramref name="index"/> (0..3) của level hiện tại, lấy từ <see cref="PlayerSpawnPoint"/>
        /// trong layout. False nếu level không đặt điểm đó (người gọi tự xếp vị trí dự phòng).
        /// </summary>
        public static bool TryGetPlayerSpawn(int index, out Vector3 position, out Quaternion rotation)
        {
            PlayerSpawnPoint point = index >= 0 && index < _playerSpawns.Length ? _playerSpawns[index] : null;
            position = point != null ? point.transform.position : Vector3.zero;
            rotation = point != null ? point.transform.rotation : Quaternion.identity;
            return point != null;
        }

        private void CachePlayerSpawns()
        {
            System.Array.Clear(_playerSpawns, 0, _playerSpawns.Length);
            if (_spawnedLayout == null) return;
            foreach (PlayerSpawnPoint point in _spawnedLayout.GetComponentsInChildren<PlayerSpawnPoint>(false))
            {
                if (point.Index < 0 || point.Index >= _playerSpawns.Length) continue;
                if (_playerSpawns[point.Index] != null)
                    Debug.LogWarning($"[LevelLoader] Layout '{_spawnedLayout.name}' có 2 PlayerSpawnPoint cùng index {point.Index}.", point);
                else _playerSpawns[point.Index] = point;
            }
        }

        private GameObject _spawnedEnvironment;

        /// <summary>
        /// Môi trường (sàn, tường, trang trí) — thuần visual, không NetworkObject nên mọi máy
        /// (host lẫn client) tự instantiate cục bộ từ cùng LevelSO, không đi qua network.
        ///
        /// Level prefab có <see cref="LevelRoot"/>: môi trường nằm ngay trong prefab đó. Mọi máy
        /// instantiate prefab; client bỏ nhánh Layout (chỉ server cần anchor), server giữ nguyên
        /// làm layout để spawn station. Prefab kiểu cũ (không LevelRoot): dùng WorldSO.environmentPrefab.
        /// </summary>
        private void SpawnEnvironmentLocally()
        {
            if (_spawnedEnvironment != null || _spawnedLayout != null) return;

            LevelSO level = GameplayLevelSelection.Resolve(_fallbackLevel);

            if (level != null && level.levelPrefab != null && level.levelPrefab.GetComponent<LevelRoot>() != null)
            {
                GameObject instance = Instantiate(level.levelPrefab);
                SceneManager.MoveGameObjectToScene(instance, gameObject.scene);

                if (IsServer)
                {
                    _spawnedLayout = instance;
                    return;
                }

                Transform layout = instance.GetComponent<LevelRoot>().Layout;
                if (layout != null) Destroy(layout.gameObject);
                _spawnedEnvironment = instance;
                return;
            }

            GameObject prefab = level != null && level.world != null ? level.world.environmentPrefab : null;
            if (prefab == null) return;

            _spawnedEnvironment = Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(_spawnedEnvironment, gameObject.scene);
        }

        private GameObject _spawnedAmbient;

        /// <summary>Lớp trang trí động của world (WorldSO.ambientPrefab) — thuần visual, chạy cục bộ từng máy.</summary>
        private void SpawnAmbientLocally()
        {
            if (_spawnedAmbient != null) return;

            LevelSO level = GameplayLevelSelection.Resolve(_fallbackLevel);
            GameObject prefab = level != null && level.world != null ? level.world.ambientPrefab : null;
            if (prefab == null) return;

            _spawnedAmbient = Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(_spawnedAmbient, gameObject.scene);
        }

        public override void OnNetworkSpawn()
        {
            SpawnEnvironmentLocally();
            SpawnAmbientLocally();

            if (!IsServer) return;

            _level = GameplayLevelSelection.Resolve(_fallbackLevel);
            if (_level == null)
            {
                Debug.LogError("[LevelLoader] Không tìm thấy LevelSO để load (fallback cũng null).");
                return;
            }

            if (_level.levelPrefab == null)
            {
                Debug.LogWarning($"[LevelLoader] Level '{_level.levelName}' chưa gán levelPrefab — map sẽ trống.");
                return;
            }

            // Không bật scene management (test thuần không NGO) thì không có Load event nào để chờ.
            if (NetworkManager.NetworkConfig == null || !NetworkManager.NetworkConfig.EnableSceneManagement)
            {
                SpawnLevel();
                return;
            }

            NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
            _subscribed = true;
            StartCoroutine(LogIfLoadEventNeverArrives());
        }

        /// <summary>
        /// Mọi client (trong đó có host) đã load xong scene chứa LevelLoader này → an toàn để spawn.
        /// </summary>
        private void HandleLoadEventCompleted(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
        {
            if (!IsServer || _layoutSpawned) return;

            // Event này phát cho mọi scene load, kể cả load MainMenu khi rời gameplay.
            if (!string.Equals(sceneName, gameObject.scene.name, StringComparison.Ordinal)) return;

            UnsubscribeFromLoadEvent();

            if (clientsTimedOut != null && clientsTimedOut.Count > 0)
            {
                Debug.LogWarning($"[LevelLoader] {clientsTimedOut.Count} client không load xong scene '{sceneName}' (timeout) — " +
                                 "vẫn spawn station nhưng client đó có thể thiếu map.");
            }

            SpawnLevel();
        }

        private IEnumerator LogIfLoadEventNeverArrives()
        {
            yield return new WaitForSecondsRealtime(_loadEventTimeout);

            if (_layoutSpawned || !_subscribed) yield break;

            Debug.LogError($"[LevelLoader] Không nhận được LoadEventCompleted cho scene '{gameObject.scene.name}' sau " +
                           $"{_loadEventTimeout}s — level không được spawn để tránh spawn vào scene cũ ở client. " +
                           "Kiểm tra scene Gameplay có được load qua NetworkManager.SceneManager.LoadScene không.");
        }

        private void SpawnLevel()
        {
            if (_layoutSpawned || _level == null || _level.levelPrefab == null) return;
            _layoutSpawned = true;

            // Level prefab có LevelRoot đã được instantiate sớm ở SpawnEnvironmentLocally.
            if (_spawnedLayout == null) _spawnedLayout = Instantiate(_level.levelPrefab);
            Debug.Log($"[LevelLoader] Load layout '{_spawnedLayout.name}' cho level '{_level.levelName}'.");

            SpawnStationsFromAnchors();

            if (_allowLegacyLayoutObjects) SpawnLegacyLayoutObjects();

            CachePlayerSpawns();
            IsCurrentLevelReady = true;
        }

        private void UnsubscribeFromLoadEvent()
        {
            if (!_subscribed) return;

            if (NetworkManager != null && NetworkManager.SceneManager != null)
            {
                NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
            }

            _subscribed = false;
        }

        public override void OnNetworkDespawn()
        {
            UnsubscribeFromLoadEvent();

            if (_spawnedEnvironment != null)
            {
                Destroy(_spawnedEnvironment);
                _spawnedEnvironment = null;
            }

            if (_spawnedAmbient != null)
            {
                Destroy(_spawnedAmbient);
                _spawnedAmbient = null;
            }

            if (IsServer)
            {
                IsCurrentLevelReady = false;
                System.Array.Clear(_playerSpawns, 0, _playerSpawns.Length);
            }

            if (!IsServer) return;

            // Khi shutdown, NGO và việc unload scene tự dọn hết — đụng vào chỉ sinh log thừa.
            if (NetworkManager != null && NetworkManager.ShutdownInProgress) return;

            // Phải Despawn trước khi Destroy layout: station là NetworkObject spawn động, hủy
            // GameObject trực tiếp sẽ không đi qua đường despawn của NGO.
            foreach (NetworkObject station in _spawnedStations)
            {
                if (station != null && station.IsSpawned) station.Despawn(destroy: true);
            }
            _spawnedStations.Clear();

            if (_spawnedLayout != null)
            {
                Destroy(_spawnedLayout);
                _spawnedLayout = null;
            }
        }

        /// <summary>
        /// Spawn station tại từng anchor. Anchor đang bị tắt = slot không dùng ở level này.
        /// </summary>
        private void SpawnStationsFromAnchors()
        {
            LevelAnchor[] anchors = _spawnedLayout.GetComponentsInChildren<LevelAnchor>(true);
            if (anchors.Length == 0)
            {
                Debug.LogWarning($"[LevelLoader] Layout '{_spawnedLayout.name}' không có LevelAnchor nào — " +
                                 "level prefab chưa được convert sang kiến trúc anchor.");
                return;
            }

            int spawnedCount = 0;
            int failedCount = 0;
            int skippedInactive = 0;

            foreach (LevelAnchor anchor in anchors)
            {
                if (!anchor.gameObject.activeInHierarchy)
                {
                    skippedInactive++;
                    continue;
                }

                if (anchor.SpawnStation(NetworkManager) != null) spawnedCount++;
                else failedCount++;
            }

            string skipped = skippedInactive > 0 ? $", bỏ qua {skippedInactive} anchor đang tắt" : string.Empty;
            string failed = failedCount > 0 ? $", LỖI {failedCount} anchor" : string.Empty;
            Debug.Log($"[LevelLoader] Spawn {spawnedCount}/{anchors.Length} station từ anchor{skipped}{failed}.");
        }

        /// <summary>
        /// Đường chuyển đổi: spawn các NetworkObject còn đặt sẵn trong layout (chưa convert sang
        /// LevelAnchor). Chúng phụ thuộc hoàn toàn vào việc hash của instance khớp
        /// DefaultNetworkPrefabs.asset nên vẫn có thể gây lỗi "NetworkPrefab could not be found"
        /// ở client. Convert xong thì tắt <see cref="_allowLegacyLayoutObjects"/>.
        ///
        /// Không chặn spawn ở đây để giữ nguyên hành vi cũ; chỉ báo lỗi sớm ngay trên server thay vì
        /// để client phát hiện lúc nhận CreateObjectMessage.
        /// </summary>
        private void SpawnLegacyLayoutObjects()
        {
            int legacyCount = 0;
            List<NetworkObject> unresolvable = new List<NetworkObject>();

            foreach (NetworkObject netObj in _spawnedLayout.GetComponentsInChildren<NetworkObject>(true))
            {
                if (netObj.IsSpawned) continue;

                legacyCount++;
                if (!IsPrefabHashResolvable(netObj.PrefabIdHash)) unresolvable.Add(netObj);

                netObj.Spawn(true);
                _spawnedStations.Add(netObj);
            }

            if (legacyCount == 0) return;

            Debug.LogWarning($"[LevelLoader] Layout '{_spawnedLayout.name}' còn {legacyCount} NetworkObject đặt sẵn kiểu cũ " +
                             "(chưa convert sang LevelAnchor) — vẫn chạy được nhưng phụ thuộc vào hash của instance trong prefab.");

            foreach (NetworkObject netObj in unresolvable)
            {
                Debug.LogError($"[LevelLoader] '{netObj.name}' (prefabHash {netObj.PrefabIdHash}) không có trong DefaultNetworkPrefabs.asset " +
                               "→ client sẽ báo 'NetworkPrefab could not be found. Is the prefab registered with Bootstrap?'. " +
                               "Convert layout sang LevelAnchor để không còn phụ thuộc hash của instance.", netObj);
            }
        }

        /// <summary>
        /// Hash này có resolve được ở client không. Client tra hash trong NetworkPrefabOverrideLinks
        /// khi nhận CreateObjectMessage (NetworkSpawnManager.cs:872), nên không có trong đó = client lỗi.
        /// </summary>
        private bool IsPrefabHashResolvable(uint prefabHash)
        {
            return NetworkManager.NetworkConfig != null &&
                   NetworkManager.NetworkConfig.Prefabs.NetworkPrefabOverrideLinks.ContainsKey(prefabHash);
        }
    }
}
