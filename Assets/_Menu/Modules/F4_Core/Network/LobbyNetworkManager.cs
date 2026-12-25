using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;
using PanicKitchen.Player;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Runtime;
using DongChiMin.Shared;
namespace PanicKitchen.Menu.Core
{
    public class PlayerLobbyState
    {
        public ulong  ClientId;
        public bool   IsReady;
        public int    CharacterIndex;
        public string PlayerName = string.Empty;
        public string AvatarUrl  = string.Empty;
        public string UserId = string.Empty;
    }

    public sealed class LobbyNetworkManager : MonoBehaviour
    {
        private static bool _isApplicationQuitting = false;
        private static LobbyNetworkManager _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            _isApplicationQuitting = false;
            _instance = null;
        }

        public static LobbyNetworkManager Instance
        {
            get
            {
                // Never resurrect the persistent singleton while Unity is tearing Play Mode down.
                // Application.isPlaying can still be true during OnApplicationQuit/OnDestroy, so
                // combining both conditions allowed a new LobbyNetworkManager to be created and
                // left behind after the scene had closed.
                if (_isApplicationQuitting) return null;

                if (_instance == null)
                {
                    _isApplicationQuitting = false;
                    _instance = FindAnyObjectByType<LobbyNetworkManager>(FindObjectsInactive.Include);
                    if (_instance == null && Application.isPlaying)
                    {
                        var go = new GameObject("LobbyNetworkManager");
                        _instance = go.AddComponent<LobbyNetworkManager>();
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        private void OnApplicationQuit()
        {
            _isApplicationQuitting = true;
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }
        }

        public event Action<List<PlayerLobbyState>> OnPlayerListChanged;
        public event Action                         OnDisconnected;

        private readonly List<PlayerLobbyState> _lobbyPlayers = new List<PlayerLobbyState>();
        /// <summary>
        /// Player gameplay do server spawn khi vào scene Gameplay và despawn khi về lobby.
        /// Lobby KHÔNG giữ NetworkObject player nào — UI lobby dựng từ <see cref="_lobbyPlayers"/>.
        /// Một người có thể sở hữu nhiều nhân vật khi level cần nhiều người hơn số người trong phòng
        /// (<see cref="LevelSO.requiredPlayers"/>); phần tử đầu là nhân vật chính.
        /// </summary>
        private readonly Dictionary<ulong, List<NetworkObject>> _spawnedPlayerObjects = new Dictionary<ulong, List<NetworkObject>>();
        private bool _callbacksBound = false;
        private bool _intentionalShutdown;
        private bool _isStarting;
        private bool _sessionInvalid;
        private int _sessionVersion;
        private int _lastCancelledSessionVersion;
        private readonly HashSet<ulong> _pendingSnapshotAcks = new HashSet<ulong>();
        private TaskCompletionSource<bool> _snapshotAcknowledged;

        public IReadOnlyList<PlayerLobbyState> LobbyPlayers => _lobbyPlayers;

        /// <summary>Người chơi (theo UserId backend) đang có mặt trong lobby hiện tại — dùng để ẩn nút mời người đã ở cùng phòng.</summary>
        public static bool IsMember(string userId)
        {
            var players = Instance != null ? Instance._lobbyPlayers : null;
            if (string.IsNullOrEmpty(userId) || players == null) return false;
            foreach (var p in players)
                if (p != null && string.Equals(p.UserId, userId, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
        public bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;
        public bool IsPreparingGame => _isStarting;

        private void Awake()
        {
            _isApplicationQuitting = false;
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SilenceNetworkLogs();
        }

        public static void SilenceNetworkLogs()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.LogLevel = LogLevel.Normal;
                if (NetworkManager.Singleton.NetworkConfig != null)
                {
                    NetworkManager.Singleton.NetworkConfig.EnableNetworkLogs = false;
                }
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_instance == this) _instance = null;
            UnbindNetworkCallbacks();
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Quay về từ Gameplay (Return to Room): kết thúc trạng thái "đang vào game"
            // để lobby UI/flow hoạt động lại như trước lúc start.
            if (string.Equals(scene.name, "MainMenu_Scene", StringComparison.OrdinalIgnoreCase))
            {
                // Resume event ở nút Return to Lobby chỉ chạy cục bộ trên host.
                // Mỗi máy phải bỏ pause còn sót từ gameplay trước khi dựng lobby:
                // timeScale không tự reset khi đổi scene (chef, animator và khói dùng scaled time).
                Time.timeScale = 1f;

                bool returnedFromGameplay = _isStarting;
                PruneDisconnectedPlayers();

                if (_isStarting)
                {
                    _isStarting = false;
                    _sessionInvalid = false;
                    GameplaySessionData.Clear();
                    GameplayLevelSelection.Clear();
                    Debug.Log("[LobbyNetworkManager] Returned to MainMenu from gameplay — lobby state reset.");
                }

                // Player gameplay không thuộc lobby: ẩn + đóng băng ngay trên mọi máy để không thấy
                // nhân vật gameplay đứng trong lobby vài frame trước khi server destroy xong.
                FreezeGameplayPlayersLocally();

                // Kết nối vẫn giữ nên đích đến là lobby ghép trận, không phải menu chính.
                // Scene vừa load xong nên LobbyUIController.OnEnable đã đăng ký listener —
                // không cần chờ frame, nhưng vẫn defer 1 frame cho chắc (panel cũ đang fade out).
                if (returnedFromGameplay && LobbyManager.HasActiveLobbySession())
                {
                    StartCoroutine(ReopenLobbyNextFrame());
                }

                return;
            }

            if (!string.Equals(scene.name, "Gameplay", StringComparison.OrdinalIgnoreCase)) return;

            // KHÔNG spawn player ngay tại đây: scene mới load xong trên server nhưng client có thể còn
            // đang async load. Spawn sớm → CreateObjectMessage tới client giữa lúc load, object rơi vào
            // scene cũ rồi bị unload → "[Invalid Destroy] ... on a non-host client". Cùng lý do với
            // LevelLoader: chờ NetworkSceneManager.OnLoadEventCompleted mới spawn.
            // Fallback: luồng lobby đã gắn sẵn từ PrepareGameSessionAsync; gắn lại ở đây cho luồng
            // không đi qua lobby và cho Retry / Next Level (load lại scene Gameplay).
            ArmGameplayPlayerSpawn();
        }

        /// <summary>
        /// Gắn handler spawn player gameplay. Gọi TRƯỚC khi scene load bắt đầu (PrepareGameSessionAsync)
        /// vì <see cref="HandleSceneLoaded"/> chỉ chạy khi scene của server đã load xong — không đảm bảo
        /// luôn sớm hơn OnLoadEventCompleted. Gỡ trước khi gắn để không trùng handler.
        /// </summary>
        private void ArmGameplayPlayerSpawn()
        {
            var sceneManager = NetworkManager.Singleton != null ? NetworkManager.Singleton.SceneManager : null;
            if (sceneManager == null) return;

            sceneManager.OnLoadEventCompleted -= HandleSceneLoadEventCompleted;
            sceneManager.OnLoadEventCompleted += HandleSceneLoadEventCompleted;
        }

        /// <summary>
        /// Mọi client đã load xong scene → ranh giới an toàn để spawn/despawn NetworkObject.
        /// Vào Gameplay: server spawn player gameplay. Về lobby: server despawn hết player gameplay.
        /// </summary>
        private void HandleSceneLoadEventCompleted(string sceneName, LoadSceneMode mode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

            if (string.Equals(sceneName, "Gameplay", StringComparison.OrdinalIgnoreCase))
            {
                StartCoroutine(SpawnGameplayPlayersWhenLevelReady());
                return;
            }

            if (string.Equals(sceneName, "MainMenu_Scene", StringComparison.OrdinalIgnoreCase))
            {
                // Rời ván: player gameplay bị hủy hoàn toàn. Quay lại ván sau thì spawn mới.
                DespawnAllPlayers();
            }
        }

        /// <summary>
        /// Spawn player gameplay cho từng người trong lobby.
        /// LevelLoader cũng spawn station ngay trong event load (handler chạy cùng lúc, chưa chắc trước ta)
        /// nên chờ 1 frame + cờ <see cref="LevelLoader.IsCurrentLevelReady"/>
        /// để có collider station trước khi chọn chỗ đặt người chơi.
        /// </summary>
        private IEnumerator SpawnGameplayPlayersWhenLevelReady()
        {
            yield return null;

            float deadline = Time.realtimeSinceStartup + 5f;
            while (!LevelLoader.IsCurrentLevelReady &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            // Intro đã pause: WaitForFixedUpdate sẽ không chạy cho tới khi người chơi bấm Start.
            // Chờ frame thường để spawn đủ nhân vật ngay dưới màn loading; FindClearGameplaySpawn
            // tự gọi Physics.SyncTransforms trước khi kiểm tra collider.
            yield return null;

            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) yield break;

            if (!LevelLoader.IsCurrentLevelReady)
            {
                Debug.LogWarning("[LobbyNetworkManager] Level chưa spawn xong sau 5s — vẫn spawn player, " +
                                 "có thể đứng trùng station.");
            }

            PruneDisconnectedPlayers();
            int playerCount = _lobbyPlayers.Count;
            if (playerCount == 0) yield break;

            // Level chia khu cần N nhân vật: thiếu người thì nhân vật dư chia vòng cho người chơi (một mình = điều khiển cả N,
            // Tab để đổi). Slot = thứ tự spawn point: trước hết nhân vật chính theo thứ tự lobby, sau đó nhân vật phụ.
            LevelSO level = GameplayLevelSelection.Resolve(null);
            int required = level != null ? Mathf.Clamp(level.requiredPlayers, 1, PlayerSpawnPoint.MaxPoints) : 1;
            int totalCharacters = Mathf.Max(playerCount, required);

            var slotsByClient = new Dictionary<ulong, List<int>>();
            for (int slot = 0; slot < totalCharacters; slot++)
            {
                ulong clientId = _lobbyPlayers[slot % playerCount].ClientId;
                if (!slotsByClient.TryGetValue(clientId, out var slots)) slotsByClient[clientId] = slots = new List<int>();
                slots.Add(slot);
            }

            foreach (var pair in slotsByClient)
                SpawnGameplayCharactersForClient(pair.Key, pair.Value, totalCharacters);
        }

        /// <summary>
        /// Mở lại UI lobby sau khi MainMenu_Scene load xong (Return to Room từ Level Summary).
        /// Defer 1 frame để chắc chắn mọi UIController của scene mới đã OnEnable/đăng ký listener,
        /// tránh raise event vào lúc chưa có ai nghe.
        /// </summary>
        private IEnumerator ReopenLobbyNextFrame()
        {
            yield return null;

            if (!LobbyManager.HasActiveLobbySession()) yield break;

            LobbyManager.NotifyReturnedToLobby();
        }

        /// <summary>
        /// Server spawn (hoặc đặt lại) các nhân vật gameplay của 1 client, mỗi nhân vật vào đúng slot spawn point.
        /// Player gameplay CHỈ tồn tại trong scene Gameplay: vào Gameplay spawn (sau khi mọi client load xong),
        /// về lobby thì despawn hẳn.
        /// </summary>
        private void SpawnGameplayCharactersForClient(ulong clientId, List<int> slots, int totalCharacters)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

            if (!_spawnedPlayerObjects.TryGetValue(clientId, out var characters))
                _spawnedPlayerObjects[clientId] = characters = new List<NetworkObject>();
            characters.RemoveAll(c => c == null || !c.IsSpawned);

            // Level trước cần nhiều nhân vật hơn level này (Retry/Next/Select Level) → bỏ nhân vật phụ thừa.
            while (characters.Count > slots.Count)
            {
                NetworkObject extra = characters[characters.Count - 1];
                characters.RemoveAt(characters.Count - 1);
                if (extra != null && extra.IsSpawned) extra.Despawn(true);
            }

            for (int i = 0; i < slots.Count; i++)
            {
                // Chỉ tái sử dụng nếu được gọi lại trong cùng scene. Khi đổi level, player cũ
                // đã bị NGO despawn cùng scene; RemoveAll ở trên loại tham chiếu cũ để spawn mới.
                if (i < characters.Count) PlaceGameplayPlayer(characters[i], slots[i], totalCharacters);
                else
                {
                    NetworkObject spawned = SpawnGameplayCharacter(clientId, slots[i], totalCharacters);
                    if (spawned != null) characters.Add(spawned);
                }
            }
        }

        private NetworkObject SpawnGameplayCharacter(ulong clientId, int slot, int totalCharacters)
        {
            var prefab = NetworkManager.Singleton.NetworkConfig != null
                ? NetworkManager.Singleton.NetworkConfig.PlayerPrefab
                : null;
            if (prefab == null)
            {
                Debug.LogError("[LobbyNetworkManager] NetworkConfig.PlayerPrefab chưa được gán — không spawn được player gameplay.");
                return null;
            }

            GetGameplaySpawnPose(slot, totalCharacters, out Vector3 spawnPosition, out Quaternion spawnRotation);
            GameObject instance = Instantiate(prefab, spawnPosition, spawnRotation);

            if (!instance.TryGetComponent<NetworkObject>(out var netObj))
            {
                Debug.LogError("[LobbyNetworkManager] Player prefab thiếu NetworkObject — không spawn được.");
                Destroy(instance);
                return null;
            }

            // PlayerInputNetworkAdapter.OnNetworkSpawn tự bật skin/mover (vì scene đang là Gameplay)
            // và server tự ghi _characterIndex từ GameplaySessionData.Snapshot (nhân vật phụ cùng skin với nhân vật chính).
            // Mỗi ván dùng player mới: không migrate qua DDOL khi Retry / Next / Select Level.
            // NGO despawn player và item DestroyWithScene khi rời scene, nên đồ cầm, tương tác,
            // coroutine ném, dash và animation không thể mang trạng thái của ván cũ sang ván mới.
            netObj.SpawnWithOwnership(clientId, destroyWithScene: true);
            return netObj;
        }

        /// <summary>
        /// Đặt player đã spawn vào vị trí an toàn nếu cần bố trí lại trong cùng scene.
        /// </summary>
        private void PlaceGameplayPlayer(NetworkObject playerObject, int slotIndex, int totalCharacters)
        {
            if (playerObject == null) return;

            GetGameplaySpawnPose(slotIndex, totalCharacters, out Vector3 spawn, out Quaternion rotation);
            // Player là owner-authority: phải nhờ owner tự dịch chuyển, server đặt transform thì bị owner ghi đè lại.
            if (playerObject.TryGetComponent<PlayerInputNetworkAdapter>(out var adapter)) adapter.Server_Teleport(spawn, rotation);
            else playerObject.transform.SetPositionAndRotation(spawn, rotation);

            if (playerObject.TryGetComponent<Rigidbody>(out var body))
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = !playerObject.IsOwner; // bản sao của client khác do NetworkTransform điều khiển
                body.useGravity = true;
            }

            if (playerObject.TryGetComponent<PlayerMover>(out var mover)) mover.enabled = playerObject.IsOwner;
        }

        /// <summary>
        /// Vị trí + hướng xuất hiện của slot: lấy PlayerSpawnPoint cùng index trong layout level; level chưa đặt điểm đó
        /// thì xếp hàng ngang quanh tâm map như trước. Vẫn qua <see cref="FindClearGameplaySpawn"/> để né station.
        /// </summary>
        private static void GetGameplaySpawnPose(int slotIndex, int totalCharacters, out Vector3 position, out Quaternion rotation)
        {
            if (LevelLoader.TryGetPlayerSpawn(slotIndex, out Vector3 point, out rotation))
            {
                position = FindClearGameplaySpawn(point);
                return;
            }

            int count = Mathf.Max(1, totalCharacters);
            int slot = Mathf.Clamp(slotIndex, 0, count - 1);
            float centeredSlot = slot - (count - 1) * 0.5f;
            position = FindClearGameplaySpawn(new Vector3(centeredSlot * 1.5f, 0f, 0f));
            rotation = Quaternion.identity;
        }

        /// <summary>
        /// Ẩn + đóng băng mọi player gameplay còn sót trên máy này (chạy ở cả host lẫn client)
        /// trong lúc chờ server despawn, để nhân vật gameplay không hiện trong scene lobby.
        /// </summary>
        private static void FreezeGameplayPlayersLocally()
        {
            PlayerSkin[] skins = FindObjectsByType<PlayerSkin>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (PlayerSkin skin in skins)
            {
                if (skin == null) continue;

                skin.SetVisible(false);

                if (skin.TryGetComponent<Rigidbody>(out var body))
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    body.isKinematic = true;
                }

                if (skin.TryGetComponent<PlayerMover>(out var mover)) mover.enabled = false;
            }
        }

        private static Vector3 FindClearGameplaySpawn(Vector3 preferredPosition)
        {
            // Start at ground level and look near screen centre if a station/item occupies it.
            Vector3[] offsets =
            {
                Vector3.zero,
                new Vector3(0f, 0f, -1.5f),
                new Vector3(0f, 0f, 1.5f),
                new Vector3(-1.5f, 0f, 0f),
                new Vector3(1.5f, 0f, 0f),
                new Vector3(0f, 0f, -3f),
                new Vector3(0f, 0f, 3f)
            };

            Physics.SyncTransforms();
            foreach (Vector3 offset in offsets)
            {
                Vector3 candidate = preferredPosition + offset;
                Vector3 bottom = candidate + Vector3.up * 0.5f;
                Vector3 top = candidate + Vector3.up * 1.7f;
                Collider[] overlaps = Physics.OverlapCapsule(
                    bottom, top, 0.45f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                bool blocked = false;
                foreach (Collider overlap in overlaps)
                {
                    if (overlap == null) continue;
                    // A floor touching the capsule bottom is valid; only geometry that
                    // rises into the player's body should reject this spawn position.
                    if (overlap.bounds.max.y <= candidate.y + 0.1f) continue;
                    // Người chơi (kể cả chính nhân vật đang được đặt lại khi Retry) không chặn spawn point:
                    // mỗi slot đã có điểm riêng, và nhân vật cũ sắp được dời đi.
                    if (overlap.GetComponentInParent<PlayerInputNetworkAdapter>() != null) continue;
                    blocked = true;
                    break;
                }

                if (!blocked)
                    return candidate;
            }

            return preferredPosition;
        }

        public bool StartHost(Allocation allocation)
        {
            if (NetworkManager.Singleton == null)
            {
                Debug.LogError("[LobbyNetworkManager] Cannot start host because NetworkManager is missing.");
                return false;
            }

            if (NetworkManager.Singleton.IsListening)
            {
                Debug.LogWarning("[LobbyNetworkManager] Cannot start host because NetworkManager is already listening.");
                return false;
            }

            _intentionalShutdown = false;
            ServerNotificationData.Instance?.ResetHostDisconnect();
            SilenceNetworkLogs();

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (transport != null)
                transport.SetRelayServerData(new RelayServerData(allocation, "dtls"));

            if (NetworkManager.Singleton.NetworkConfig != null)
                NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
            NetworkManager.Singleton.ConnectionApprovalCallback = ApprovalCheck;
            BindEventCallbacks();
            bool started = NetworkManager.Singleton.StartHost();
            if (!started)
            {
                Debug.LogError("[LobbyNetworkManager] StartHost via Relay failed.");
                return false;
            }
            BindMessageHandlers();

            if (_lobbyPlayers.Find(p => p.ClientId == NetworkManager.Singleton.LocalClientId) == null)
            {
                _lobbyPlayers.Add(new PlayerLobbyState
                {
                    ClientId   = NetworkManager.Singleton.LocalClientId,
                    IsReady    = false,
                    CharacterIndex = CharacterSessionData.LocalCharacterIndex,
                    PlayerName = !string.IsNullOrEmpty(UserSession.Username) ? UserSession.Username : "Host",
                    AvatarUrl  = UserSession.AvatarUrl ?? string.Empty,
                    UserId     = UserSession.UserId ?? string.Empty
                });
            }

            // Lobby không giữ NetworkObject player nào — player gameplay được spawn khi vào scene Gameplay.
            BroadcastLobbyState();
            return true;
        }

        public void StartOfflineHost()
        {
            if (NetworkManager.Singleton == null) return;
            SilenceNetworkLogs();

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (transport != null)
            {
                transport.SetConnectionData("127.0.0.1", 7777);
            }

            if (NetworkManager.Singleton.NetworkConfig != null)
                NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
            NetworkManager.Singleton.ConnectionApprovalCallback = ApprovalCheck;

            BindEventCallbacks();

            if (!NetworkManager.Singleton.IsListening)
            {
                bool started = NetworkManager.Singleton.StartHost();
                if (!started)
                {
                    Debug.LogError("[LobbyNetworkManager] StartOfflineHost failed.");
                    return;
                }
            }

            BindMessageHandlers();

            if (_lobbyPlayers.Find(p => p.ClientId == NetworkManager.Singleton.LocalClientId) == null)
            {
                _lobbyPlayers.Add(new PlayerLobbyState
                {
                    ClientId       = NetworkManager.Singleton.LocalClientId,
                    IsReady        = false,
                    CharacterIndex = DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex,
                    PlayerName     = !string.IsNullOrEmpty(UserSession.Username) ? UserSession.Username : "Host",
                    AvatarUrl      = UserSession.AvatarUrl ?? string.Empty
                });
            }

            BroadcastLobbyState();
        }

        /// <summary>
        /// Tutorial chơi một mình: host offline (không Relay, không backend lobby) + snapshot 1 người với LobbyCode rỗng.
        /// LobbyCode rỗng là dấu hiệu "không có phòng" để gameplay không đòi Return to Room / báo kết quả lên backend.
        /// Gọi xong thì caller load scene Gameplay (<c>GameFlowManager.GoToGameplay</c>).
        /// </summary>
        public bool PrepareSoloTutorial(LevelSO level)
        {
            if (level == null || NetworkManager.Singleton == null || NetworkManager.Singleton.IsListening) return false;

            string mapId = !string.IsNullOrWhiteSpace(level.ID) ? level.ID : level.name;
            if (!GameplayLevelSelection.Prepare(level, mapId)) return false;

            _intentionalShutdown = false;
            StartOfflineHost();
            if (!NetworkManager.Singleton.IsListening)
            {
                GameplayLevelSelection.Clear();
                return false;
            }

            PlayerLobbyState host = _lobbyPlayers.Find(p => p.ClientId == NetworkManager.Singleton.LocalClientId);
            if (host == null)
            {
                Shutdown();
                GameplayLevelSelection.Clear();
                return false;
            }
            host.IsReady = true;
            host.UserId = UserSession.UserId ?? string.Empty;

            _isStarting = true;
            _sessionInvalid = false;
            ArmGameplayPlayerSpawn();
            GameplaySessionData.SetSnapshot(new GameSessionSnapshot
            {
                Version = ++_sessionVersion,
                LobbyCode = string.Empty,
                MapId = mapId,
                Players = new[]
                {
                    new SessionPlayerInfo
                    {
                        ClientId = host.ClientId,
                        UserId = host.UserId,
                        PlayerName = host.PlayerName,
                        AvatarUrl = host.AvatarUrl,
                        CharacterIndex = host.CharacterIndex,
                        IsReady = true
                    }
                }
            });
            return true;
        }

        /// <returns>false nếu Netcode không khởi động được client (caller báo lỗi ngay, không chờ hết timeout).</returns>
        public bool StartClient(JoinAllocation joinAllocation)
        {
            if (NetworkManager.Singleton == null) return false;
            _intentionalShutdown = false;
            ServerNotificationData.Instance?.ResetHostDisconnect();
            SilenceNetworkLogs();

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (transport != null)
                transport.SetRelayServerData(new RelayServerData(joinAllocation, "dtls"));

            if (NetworkManager.Singleton.NetworkConfig != null)
                NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;

            BindEventCallbacks();
            bool started = NetworkManager.Singleton.StartClient();
            BindMessageHandlers();
            return started;
        }

        public void RebindMessageHandlers()
        {
            BindEventCallbacks();
            BindMessageHandlers();
        }

        public void Shutdown()
        {
            _intentionalShutdown = true;
            CancelGamePreparation();
            UnbindNetworkCallbacks();
            // Include PlayerObjects created by NetworkManager itself. They are not in
            // _spawnedPlayerObjects, which only tracks our gameplay spawns.
            var playerObjects = FindObjectsByType<PlayerInputNetworkAdapter>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            {
                foreach (var player in playerObjects)
                {
                    if (player != null && player.NetworkObject != null && player.NetworkObject.IsSpawned)
                        player.NetworkObject.Despawn(true);
                }
            }
            DespawnAllPlayers();

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.ConnectionApprovalCallback = null;
                NetworkManager.Singleton.Shutdown();
            }
            StartCoroutine(DestroyRemainingPlayersAfterShutdown(playerObjects));
            _lobbyPlayers.Clear();
            _lastCancelledSessionVersion = 0;
            CharacterSessionData.Clear();
        }

        private static IEnumerator DestroyRemainingPlayersAfterShutdown(PlayerInputNetworkAdapter[] playerObjects)
        {
            // NGO shutdown can complete after the call returns. Keep the references
            // from this lobby so a later connection cannot be affected.
            for (int frame = 0; frame < 120 && NetworkManager.Singleton != null &&
                 NetworkManager.Singleton.ShutdownInProgress; frame++)
                yield return null;

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                yield break;

            foreach (var player in playerObjects)
            {
                if (player != null)
                    Destroy(player.gameObject);
            }
        }

        private const byte MSG_READY_STATE_CLIENT_TO_SERVER  = 1;
        private const byte MSG_SYNC_PLAYERS_SERVER_TO_CLIENT = 2;
        private const byte MSG_SESSION_SNAPSHOT              = 3;
        private const byte MSG_PLAYER_INFO_CLIENT_TO_SERVER  = 4;
        private const byte MSG_CHARACTER_SELECT_CLIENT_TO_SERVER = 5;
        private const byte MSG_SESSION_ACK                   = 6;
        private const byte MSG_SESSION_CANCEL                = 7;
        private const byte MSG_SELECTED_MAP                  = 8;

        private void BindEventCallbacks()
        {
            if (NetworkManager.Singleton == null || _callbacksBound) return;
            _callbacksBound = true;
            NetworkManager.Singleton.OnClientConnectedCallback  += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
            NetworkManager.Singleton.OnTransportFailure         += OnTransportFailure;
        }

        private void BindMessageHandlers()
        {
            if (NetworkManager.Singleton?.CustomMessagingManager == null) return;
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_READY_STATE_CLIENT_TO_SERVER),  OnReceiveReadyStateFromClient);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_SYNC_PLAYERS_SERVER_TO_CLIENT), OnReceiveSyncFromServer);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_SESSION_SNAPSHOT), OnReceiveSessionSnapshot);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_PLAYER_INFO_CLIENT_TO_SERVER),  OnReceivePlayerInfoFromClient);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_CHARACTER_SELECT_CLIENT_TO_SERVER), OnReceiveCharacterSelectFromClient);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_SESSION_ACK), OnReceiveSessionAck);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_SESSION_CANCEL), OnReceiveSessionCancel);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_SELECTED_MAP), OnReceiveSelectedMap);
        }

        private void UnbindNetworkCallbacks()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= HandleSceneLoadEventCompleted;
            }

            if (NetworkManager.Singleton == null || !_callbacksBound) return;
            _callbacksBound = false;
            NetworkManager.Singleton.OnClientConnectedCallback  -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            NetworkManager.Singleton.OnTransportFailure         -= OnTransportFailure;

            if (NetworkManager.Singleton.CustomMessagingManager != null)
            {
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_READY_STATE_CLIENT_TO_SERVER));
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_SYNC_PLAYERS_SERVER_TO_CLIENT));
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_SESSION_SNAPSHOT));
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_PLAYER_INFO_CLIENT_TO_SERVER));
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_CHARACTER_SELECT_CLIENT_TO_SERVER));
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_SESSION_ACK));
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_SESSION_CANCEL));
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_SELECTED_MAP));
            }
        }

        private void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            if (_isStarting)
            {
                response.Approved = false;
                response.Reason = "Game is starting.";
            }
            else if (_lobbyPlayers.Count >= 4)
            {
                response.Approved = false;
                response.Reason   = "Lobby is full!";
            }
            else
            {
                response.Approved           = true;
                response.CreatePlayerObject = false;
            }
        }

        private void OnClientConnected(ulong clientId)
        {
            if (!NetworkManager.Singleton.IsServer) return;

            if (_lobbyPlayers.Find(p => p.ClientId == clientId) == null)
            {
                // Host tự kết nối (StartHost) cũng đi qua đây trước khi được thêm kèm thông tin — giữ nhân vật đã chọn,
                // nếu để mặc định 0 thì danh sách phát ra sẽ kéo lựa chọn của host về nhân vật đầu tiên.
                bool isHostSelf = clientId == NetworkManager.Singleton.LocalClientId;
                _lobbyPlayers.Add(new PlayerLobbyState
                {
                    ClientId = clientId,
                    IsReady = false,
                    CharacterIndex = isHostSelf ? CharacterSessionData.LocalCharacterIndex : 0,
                    PlayerName = isHostSelf && !string.IsNullOrEmpty(UserSession.Username) ? UserSession.Username : string.Empty,
                    AvatarUrl = isHostSelf ? UserSession.AvatarUrl ?? string.Empty : string.Empty,
                    UserId = isHostSelf ? UserSession.UserId ?? string.Empty : string.Empty
                });
            }

            // Lobby không spawn player object: client mới chỉ cần có mặt trong danh sách lobby.
            BroadcastLobbyState();
            // Level đã chọn trước khi người này vào (vd. tự chọn lúc tạo phòng) chỉ được phát cho người có mặt lúc đó => gửi riêng.
            if (clientId != NetworkManager.Singleton.LocalClientId) SendSelectedMapTo(clientId);
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            {
                if (_isStarting)
                {
                    _sessionInvalid = true;
                    _snapshotAcknowledged?.TrySetResult(false);
                }
                // Xóa khỏi danh sách trước: lỗi khi despawn nhân vật không được để lại "người chơi ảo" trong phòng.
                _lobbyPlayers.RemoveAll(p => p.ClientId == clientId);
                try { DespawnPlayerForClient(clientId); }
                catch (Exception exception) { Debug.LogException(exception); }
                BroadcastLobbyState();
            }
            else if (!_intentionalShutdown && NetworkManager.Singleton != null &&
                     (clientId == NetworkManager.Singleton.LocalClientId || clientId == NetworkManager.ServerClientId))
            {
                OnDisconnected?.Invoke();
            }
        }

        /// <summary>
        /// Host: đối chiếu danh sách phòng với kết nối Netcode thật, gỡ người đã ngắt kết nối mà vẫn còn trong danh sách.
        /// Chạy ở các mốc quan trọng (về lobby, spawn nhân vật, bắt đầu ván, kick) làm lớp bảo vệ thứ hai cho callback ngắt kết nối.
        /// </summary>
        public void PruneDisconnectedPlayers()
        {
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsServer || !network.IsListening || network.ShutdownInProgress) return;

            var connected = new HashSet<ulong>(network.ConnectedClientsIds);
            int removed = _lobbyPlayers.RemoveAll(p => p.ClientId != NetworkManager.ServerClientId && !connected.Contains(p.ClientId));
            if (removed == 0) return;
            Debug.LogWarning($"[LobbyNetworkManager] Removed {removed} disconnected player(s) from the lobby list.");
            BroadcastLobbyState();
        }

        /// <summary>
        /// Host: đưa người vừa bị kick (backend đã xóa thành viên + gửi thông báo) ra khỏi phiên Netcode. Chờ một nhịp để client
        /// tự rời theo thông báo kick; quá hạn thì ngắt kết nối từ phía host nên luôn kick được.
        /// </summary>
        public void RemoveKickedPlayer(string userId)
        {
            PruneDisconnectedPlayers();
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsServer || string.IsNullOrEmpty(userId)) return;
            var player = _lobbyPlayers.Find(p => string.Equals(p.UserId, userId, StringComparison.OrdinalIgnoreCase));
            if (player != null && player.ClientId != NetworkManager.ServerClientId)
                StartCoroutine(DisconnectKickedPlayer(player));
        }

        private IEnumerator DisconnectKickedPlayer(PlayerLobbyState player)
        {
            yield return new WaitForSecondsRealtime(3f);
            var network = NetworkManager.Singleton;
            // So sánh đúng object: người này rời rồi vào lại (được mời) thì là một mục khác, không được ngắt nhầm.
            if (network == null || !network.IsServer || !_lobbyPlayers.Contains(player)) yield break;
            if (network.ConnectedClients.ContainsKey(player.ClientId))
                network.DisconnectClient(player.ClientId, "You were removed from the lobby.");
            if (_lobbyPlayers.Remove(player)) BroadcastLobbyState();
        }

        public void PrepareForShutdown() => _intentionalShutdown = true;

        private void OnTransportFailure()
        {
            if (!_intentionalShutdown) OnDisconnected?.Invoke();
        }
        public void SendReadyState(bool isReady)
        {
            if (NetworkManager.Singleton == null || _isStarting) return;

            if (NetworkManager.Singleton.IsServer)
            {
                var p = _lobbyPlayers.Find(x => x.ClientId == NetworkManager.Singleton.LocalClientId);
                if (p != null) p.IsReady = isReady;
                BroadcastLobbyState();
            }
            else
            {
                using FastBufferWriter writer = new FastBufferWriter(1, Allocator.Temp);
                writer.WriteValueSafe(isReady);
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(nameof(MSG_READY_STATE_CLIENT_TO_SERVER), NetworkManager.ServerClientId, writer);
            }
        }

        public void SendPlayerInfo(string playerName, string avatarUrl = "", string userId = "")
        {
            if (NetworkManager.Singleton == null || _isStarting) return;

            if (NetworkManager.Singleton.IsServer)
            {
                var p = _lobbyPlayers.Find(x => x.ClientId == NetworkManager.Singleton.LocalClientId);
                if (p != null)
                {
                    p.PlayerName = playerName;
                    p.AvatarUrl  = avatarUrl;
                    p.UserId     = userId;
                }
                BroadcastLobbyState();
            }
            else
            {
                if (NetworkManager.Singleton.CustomMessagingManager == null || !NetworkManager.Singleton.IsConnectedClient)
                    return;

                using FastBufferWriter writer = new FastBufferWriter(FixedString64Bytes.UTF8MaxLengthInBytes * 2 + FixedString512Bytes.UTF8MaxLengthInBytes + 4, Allocator.Temp);
                writer.WriteValueSafe(new FixedString64Bytes(playerName ?? string.Empty));
                writer.WriteValueSafe(new FixedString512Bytes(avatarUrl ?? string.Empty));
                writer.WriteValueSafe(new FixedString64Bytes(userId ?? string.Empty));
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(nameof(MSG_PLAYER_INFO_CLIENT_TO_SERVER), NetworkManager.ServerClientId, writer);
            }
        }

        public void SendCharacterSelect(int characterIndex)
        {
            if (_isStarting) return;
            DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex = characterIndex;
            if (NetworkManager.Singleton == null) return;

            if (NetworkManager.Singleton.IsServer)
            {
                var p = _lobbyPlayers.Find(x => x.ClientId == NetworkManager.Singleton.LocalClientId);
                if (p != null)
                {
                    // Nhân vật chỉ được ghi vào player object lúc spawn ở Gameplay (qua snapshot),
                    // nên ở lobby chỉ cần cập nhật danh sách.
                    p.CharacterIndex = characterIndex;
                    BroadcastLobbyState();
                }
            }
            else
            {
                if (NetworkManager.Singleton.CustomMessagingManager == null || !NetworkManager.Singleton.IsConnectedClient)
                    return;

                using FastBufferWriter writer = new FastBufferWriter(4, Allocator.Temp);
                writer.WriteValueSafe(characterIndex);
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(nameof(MSG_CHARACTER_SELECT_CLIENT_TO_SERVER), NetworkManager.ServerClientId, writer);
            }
        }

        public async Task<bool> PrepareGameSessionAsync(string lobbyCode, string mapId, LevelSO level)
        {
            var network = NetworkManager.Singleton;
            if (!_isStarting) PruneDisconnectedPlayers(); // người đã mất kết nối không bao giờ trả ACK
            if (network == null || !network.IsServer || _isStarting || _lobbyPlayers.Count == 0 ||
                string.IsNullOrWhiteSpace(lobbyCode) || !GameplayLevelSelection.Prepare(level, mapId))
                return false;
            foreach (var player in _lobbyPlayers)
                if ((player.ClientId != NetworkManager.ServerClientId && !player.IsReady) ||
                    string.IsNullOrWhiteSpace(player.UserId) || string.IsNullOrWhiteSpace(player.PlayerName)) return false;

            _isStarting = true;
            _sessionInvalid = false;

            // Chuẩn bị handler spawn player gameplay TRƯỚC khi scene Gameplay được load
            // (LobbyController gọi LoadScene ngay sau hàm này).
            ArmGameplayPlayerSpawn();

            var snapshot = new GameSessionSnapshot
            {
                Version = ++_sessionVersion,
                LobbyCode = lobbyCode,
                MapId = mapId,
                Players = new SessionPlayerInfo[_lobbyPlayers.Count]
            };
            _pendingSnapshotAcks.Clear();
            for (int i = 0; i < _lobbyPlayers.Count; i++)
            {
                var player = _lobbyPlayers[i];
                snapshot.Players[i] = new SessionPlayerInfo
                {
                    ClientId = player.ClientId,
                    UserId = player.UserId,
                    PlayerName = player.PlayerName,
                    AvatarUrl = player.AvatarUrl,
                    CharacterIndex = player.CharacterIndex,
                    IsReady = player.IsReady
                };
                if (player.ClientId != NetworkManager.ServerClientId)
                    _pendingSnapshotAcks.Add(player.ClientId);
            }
            GameplaySessionData.SetSnapshot(snapshot);

            _snapshotAcknowledged = new TaskCompletionSource<bool>();
            using (var writer = new FastBufferWriter(4096, Allocator.Temp))
            {
                writer.WriteValueSafe(snapshot.Version);
                writer.WriteValueSafe(new FixedString64Bytes(snapshot.LobbyCode));
                writer.WriteValueSafe(new FixedString128Bytes(snapshot.MapId));
                writer.WriteValueSafe(snapshot.Players.Length);
                foreach (var player in snapshot.Players)
                {
                    writer.WriteValueSafe(player.ClientId);
                    writer.WriteValueSafe(new FixedString64Bytes(player.UserId));
                    writer.WriteValueSafe(new FixedString64Bytes(player.PlayerName));
                    writer.WriteValueSafe(new FixedString512Bytes(player.AvatarUrl));
                    writer.WriteValueSafe(player.CharacterIndex);
                    writer.WriteValueSafe(player.IsReady);
                }
                foreach (ulong clientId in _pendingSnapshotAcks)
                    network.CustomMessagingManager.SendNamedMessage(nameof(MSG_SESSION_SNAPSHOT), clientId, writer);
            }

            if (_pendingSnapshotAcks.Count == 0) return IsPreparedSessionValid;
            var ackTask = _snapshotAcknowledged.Task;
            var completed = await Task.WhenAny(ackTask, Task.Delay(10000));
            bool acknowledged = completed == ackTask && await ackTask && IsPreparedSessionValid;
            if (!acknowledged) CancelGamePreparation();
            return acknowledged;
        }

        public void BroadcastSelectedMap(string mapId)
        {
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsServer || _isStarting || string.IsNullOrWhiteSpace(mapId)) return;
            using var writer = new FastBufferWriter(FixedString128Bytes.UTF8MaxLengthInBytes + 4, Allocator.Temp);
            writer.WriteValueSafe(new FixedString128Bytes(mapId));
            network.CustomMessagingManager.SendNamedMessageToAll(nameof(MSG_SELECTED_MAP), writer);
        }

        private void SendSelectedMapTo(ulong clientId)
        {
            var network = NetworkManager.Singleton;
            string mapId = LobbyData.Instance != null ? LobbyData.Instance.SelectedMap : null;
            if (network == null || !network.IsServer || _isStarting || string.IsNullOrWhiteSpace(mapId) ||
                network.CustomMessagingManager == null) return;
            using var writer = new FastBufferWriter(FixedString128Bytes.UTF8MaxLengthInBytes + 4, Allocator.Temp);
            writer.WriteValueSafe(new FixedString128Bytes(mapId));
            network.CustomMessagingManager.SendNamedMessage(nameof(MSG_SELECTED_MAP), clientId, writer);
        }

        private void OnReceiveSelectedMap(ulong senderId, FastBufferReader messagePayload)
        {
            if (NetworkManager.Singleton == null || NetworkManager.Singleton.IsServer ||
                senderId != NetworkManager.ServerClientId || _isStarting) return;
            messagePayload.ReadValueSafe(out FixedString128Bytes mapId);
            var controller = FindAnyObjectByType<LobbyController>(FindObjectsInactive.Include);
            if (controller == null || controller.FindLevel(mapId.ToString()) == null) return;
            controller.ApplySelectedLevelFromHost(mapId.ToString());
        }

        public void CancelGamePreparation()
        {
            _snapshotAcknowledged?.TrySetResult(false);
            _snapshotAcknowledged = null;
            _pendingSnapshotAcks.Clear();
            if (_isStarting && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer &&
                NetworkManager.Singleton.CustomMessagingManager != null)
            {
                using var writer = new FastBufferWriter(4, Allocator.Temp);
                writer.WriteValueSafe(_sessionVersion);
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(nameof(MSG_SESSION_CANCEL), writer);
            }
            _isStarting = false;
            _sessionInvalid = false;
            GameplaySessionData.Clear();
            GameplayLevelSelection.Clear();
        }

        public bool IsPreparedSessionValid
        {
            get
            {
                var snapshot = GameplaySessionData.Snapshot;
                if (!_isStarting || _sessionInvalid || snapshot == null || snapshot.Players.Length != _lobbyPlayers.Count)
                    return false;
                foreach (var player in snapshot.Players)
                    if (_lobbyPlayers.Find(p => p.ClientId == player.ClientId) == null) return false;
                return true;
            }
        }

        private void OnReceiveReadyStateFromClient(ulong senderId, FastBufferReader messagePayload)
        {
            if (!NetworkManager.Singleton.IsServer || _isStarting) return;

            messagePayload.ReadValueSafe(out bool isReady);
            var p = _lobbyPlayers.Find(x => x.ClientId == senderId);
            if (p != null) { p.IsReady = isReady; BroadcastLobbyState(); }
        }

        private void OnReceivePlayerInfoFromClient(ulong senderId, FastBufferReader messagePayload)
        {
            if (!NetworkManager.Singleton.IsServer || _isStarting) return;

            messagePayload.ReadValueSafe(out FixedString64Bytes nameFixed);
            messagePayload.ReadValueSafe(out FixedString512Bytes avatarFixed);
            messagePayload.ReadValueSafe(out FixedString64Bytes userIdFixed);
            var p = _lobbyPlayers.Find(x => x.ClientId == senderId);
            if (p != null)
            {
                p.PlayerName = nameFixed.ToString();
                p.AvatarUrl  = avatarFixed.ToString();
                p.UserId     = userIdFixed.ToString();
                BroadcastLobbyState();
            }
        }

        private void OnReceiveCharacterSelectFromClient(ulong senderId, FastBufferReader messagePayload)
        {
            if (!NetworkManager.Singleton.IsServer || _isStarting) return;

            messagePayload.ReadValueSafe(out int characterIndex);
            var p = _lobbyPlayers.Find(x => x.ClientId == senderId);
            if (p != null)
            {
                // Chỉ lưu vào danh sách lobby; player object nhận nhân vật lúc spawn ở Gameplay.
                p.CharacterIndex = characterIndex;
                BroadcastLobbyState();
            }
        }

        private void BroadcastLobbyState()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkManager.Singleton.CustomMessagingManager != null)
            {
                int bufferSize = 4 + _lobbyPlayers.Count * (FixedString64Bytes.UTF8MaxLengthInBytes * 2 + FixedString512Bytes.UTF8MaxLengthInBytes + 20);
                using FastBufferWriter writer = new FastBufferWriter(bufferSize, Allocator.Temp);
                writer.WriteValueSafe((int)_lobbyPlayers.Count);
                foreach (var p in _lobbyPlayers)
                {
                    writer.WriteValueSafe(p.ClientId);
                    writer.WriteValueSafe(p.IsReady);
                    writer.WriteValueSafe(p.CharacterIndex);
                    writer.WriteValueSafe(new FixedString64Bytes(p.PlayerName ?? string.Empty));
                    writer.WriteValueSafe(new FixedString512Bytes(p.AvatarUrl ?? string.Empty));
                    writer.WriteValueSafe(new FixedString64Bytes(p.UserId ?? string.Empty));
                }
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(nameof(MSG_SYNC_PLAYERS_SERVER_TO_CLIENT), writer);
            }

            OnPlayerListChanged?.Invoke(new List<PlayerLobbyState>(_lobbyPlayers));
        }

        private void OnReceiveSyncFromServer(ulong senderId, FastBufferReader messagePayload)
        {
            if (NetworkManager.Singleton.IsServer) return;

            messagePayload.ReadValueSafe(out int count);
            _lobbyPlayers.Clear();
            for (int i = 0; i < count; i++)
            {
                messagePayload.ReadValueSafe(out ulong clientId);
                messagePayload.ReadValueSafe(out bool isReady);
                messagePayload.ReadValueSafe(out int charIdx);
                messagePayload.ReadValueSafe(out FixedString64Bytes nameFixed);
                messagePayload.ReadValueSafe(out FixedString512Bytes avatarFixed);
                messagePayload.ReadValueSafe(out FixedString64Bytes userIdFixed);
                _lobbyPlayers.Add(new PlayerLobbyState
                {
                    ClientId       = clientId,
                    IsReady        = isReady,
                    CharacterIndex = charIdx,
                    PlayerName     = nameFixed.ToString(),
                    AvatarUrl      = avatarFixed.ToString(),
                    UserId         = userIdFixed.ToString()
                });
            }
            OnPlayerListChanged?.Invoke(new List<PlayerLobbyState>(_lobbyPlayers));
        }

        private void OnReceiveSessionSnapshot(ulong senderId, FastBufferReader messagePayload)
        {
            Debug.Log($"[LobbyNetworkManager] Received session snapshot from server (senderId={senderId}).");
            if (NetworkManager.Singleton == null || NetworkManager.Singleton.IsServer || senderId != NetworkManager.ServerClientId) return;
            messagePayload.ReadValueSafe(out int version);
            messagePayload.ReadValueSafe(out FixedString64Bytes lobbyCode);
            messagePayload.ReadValueSafe(out FixedString128Bytes mapId);
            messagePayload.ReadValueSafe(out int count);
            if (version <= _lastCancelledSessionVersion || count < 1 || count > 4 || LobbyData.Instance == null ||
                LobbyData.Instance.LobbyCode != lobbyCode.ToString()) return;

            var snapshot = new GameSessionSnapshot
            {
                Version = version,
                LobbyCode = lobbyCode.ToString(),
                MapId = mapId.ToString(),
                Players = new SessionPlayerInfo[count]
            };
            bool containsLocalPlayer = false;
            for (int i = 0; i < count; i++)
            {
                messagePayload.ReadValueSafe(out ulong clientId);
                messagePayload.ReadValueSafe(out FixedString64Bytes userId);
                messagePayload.ReadValueSafe(out FixedString64Bytes playerName);
                messagePayload.ReadValueSafe(out FixedString512Bytes avatarUrl);
                messagePayload.ReadValueSafe(out int characterIndex);
                messagePayload.ReadValueSafe(out bool isReady);
                snapshot.Players[i] = new SessionPlayerInfo
                {
                    ClientId = clientId,
                    UserId = userId.ToString(),
                    PlayerName = playerName.ToString(),
                    AvatarUrl = avatarUrl.ToString(),
                    CharacterIndex = characterIndex,
                    IsReady = isReady
                };
                if (clientId == NetworkManager.Singleton.LocalClientId) containsLocalPlayer = true;
            }
            if (!containsLocalPlayer) return;
            var lobbyController = FindAnyObjectByType<LobbyController>(FindObjectsInactive.Include);
            LevelSO level = lobbyController != null ? lobbyController.FindLevel(snapshot.MapId) : null;
            if (!GameplayLevelSelection.Prepare(level, snapshot.MapId))
            {
                Debug.LogError($"[LobbyNetworkManager] Missing level asset for '{snapshot.MapId}'.");
                return;
            }
            GameplaySessionData.SetSnapshot(snapshot);
            LobbyData.Instance.SetSelectedMap(snapshot.MapId);
            _isStarting = true;
            LobbyManager.NotifyGameplayStartRequested();
            using var writer = new FastBufferWriter(4, Allocator.Temp);
            writer.WriteValueSafe(version);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(nameof(MSG_SESSION_ACK), NetworkManager.ServerClientId, writer);
        }

        private void OnReceiveSessionAck(ulong senderId, FastBufferReader messagePayload)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || !_isStarting) return;
            messagePayload.ReadValueSafe(out int version);
            if (version != _sessionVersion || !_pendingSnapshotAcks.Remove(senderId)) return;
            if (_pendingSnapshotAcks.Count == 0) _snapshotAcknowledged?.TrySetResult(true);
        }

        private void OnReceiveSessionCancel(ulong senderId, FastBufferReader messagePayload)
        {
            if (NetworkManager.Singleton == null || NetworkManager.Singleton.IsServer || senderId != NetworkManager.ServerClientId) return;
            messagePayload.ReadValueSafe(out int version);
            _lastCancelledSessionVersion = Math.Max(_lastCancelledSessionVersion, version);
            if (GameplaySessionData.Snapshot?.Version != version) return;
            _isStarting = false;
            LobbyManager.NotifyGameplayStartCancelled();
            GameplaySessionData.Clear();
            GameplayLevelSelection.Clear();
        }

        private void DespawnPlayerForClient(ulong clientId)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            if (_spawnedPlayerObjects.TryGetValue(clientId, out var characters))
            {
                DespawnCharacters(characters);
                _spawnedPlayerObjects.Remove(clientId);
            }
        }

        private void DespawnAllPlayers()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            foreach (var kvp in _spawnedPlayerObjects) DespawnCharacters(kvp.Value);
            _spawnedPlayerObjects.Clear();
        }

        private static void DespawnCharacters(List<NetworkObject> characters)
        {
            if (characters == null) return;
            foreach (NetworkObject character in characters)
                if (character != null && character.IsSpawned) character.Despawn(true);
            characters.Clear();
        }
    }
}
