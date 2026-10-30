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
                if (_isApplicationQuitting && !Application.isPlaying) return null;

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
        private readonly Dictionary<ulong, NetworkObject> _spawnedPlayerObjects = new Dictionary<ulong, NetworkObject>();
        private Transform[] _spawnPoints;
        private bool _callbacksBound = false;
        private bool _intentionalShutdown;
        private bool _isStarting;
        private bool _sessionInvalid;
        private int _sessionVersion;
        private int _lastCancelledSessionVersion;
        private readonly HashSet<ulong> _pendingSnapshotAcks = new HashSet<ulong>();
        private TaskCompletionSource<bool> _snapshotAcknowledged;

        public IReadOnlyList<PlayerLobbyState> LobbyPlayers => _lobbyPlayers;
        public bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;
        public bool IsPreparingGame => _isStarting;

        public void SetSpawnPoints(Transform[] points)
        {
            _spawnPoints = points;
        }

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
                if (_isStarting)
                {
                    _isStarting = false;
                    _sessionInvalid = false;
                    GameplaySessionData.Clear();
                    GameplayLevelSelection.Clear();
                    Debug.Log("[LobbyNetworkManager] Returned to MainMenu from gameplay — lobby state reset.");
                }
                return;
            }

            if (!string.Equals(scene.name, "Gameplay", StringComparison.OrdinalIgnoreCase)) return;

            Debug.Log("[LobbyNetworkManager] Gameplay scene loaded. Restoring player objects and physics.");

            // The same network player is used in lobby and gameplay. Lobby intentionally
            // hides its renderer and freezes physics; restore both when the gameplay scene loads.
            PlayerSkin[] skins = FindObjectsByType<PlayerSkin>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < skins.Length; i++)
            {
                PlayerSkin skin = skins[i];
                if (skin == null) continue;

                GameObject player = skin.gameObject;
                player.SetActive(true);
                NetworkObject networkObject = player.GetComponent<NetworkObject>();
                ulong clientId = networkObject != null ? networkObject.OwnerClientId : 0;
                var inputAdapter = player.GetComponent<PlayerInputNetworkAdapter>();
                if (inputAdapter != null) skin.SetCharacter(inputAdapter.CharacterIndex);
                skin.SetVisible(true);

                Rigidbody body = player.GetComponent<Rigidbody>();
                if (body != null)
                {
                    body.isKinematic = false;
                    body.useGravity = true;
                }

                if (player.TryGetComponent<PlayerMover>(out PlayerMover mover))
                {
                    mover.enabled = true;
                }

                if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
                {
                    int slot = Mathf.Max(0, _lobbyPlayers.FindIndex(p => p.ClientId == clientId));
                    int playerCount = Mathf.Max(1, _lobbyPlayers.Count);
                    float centeredSlot = slot - (playerCount - 1) * 0.5f;
                    if (body != null) body.isKinematic = true;
                    StartCoroutine(PlacePlayerAfterGameplaySetup(
                        player, body, new Vector3(centeredSlot * 1.5f, 0f, 0f)));
                }
            }
        }

        private IEnumerator PlacePlayerAfterGameplaySetup(GameObject player, Rigidbody body, Vector3 preferredPosition)
        {
            // Gameplay stations are spawned by the server after the scene load event completes
            // (see LevelLoader). Wait until their colliders exist before choosing a clear ground position.
            yield return null;

            // Station được server spawn sau NetworkSceneManager.OnLoadEventCompleted (xem LevelLoader),
            // nên phải chờ cờ ready mới có collider để tránh. Hết thời gian chờ vẫn đặt để không treo game.
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!PanicKitchen.Network.Gameplay.LevelLoader.IsCurrentLevelReady && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            yield return new WaitForFixedUpdate();
            if (player == null) yield break;

            if (!PanicKitchen.Network.Gameplay.LevelLoader.IsCurrentLevelReady)
            {
                Debug.LogWarning("[LobbyNetworkManager] Level chưa spawn xong sau 5s — đặt người chơi theo vị trí mặc định, " +
                                 "có thể trùng station.");
            }

            Vector3 spawnPosition = FindClearGameplaySpawn(preferredPosition);
            player.transform.SetPositionAndRotation(spawnPosition, Quaternion.identity);
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = false;
                body.useGravity = true;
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

            SpawnPlayerForClient(NetworkManager.Singleton.LocalClientId, 0);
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

            SpawnPlayerForClient(NetworkManager.Singleton.LocalClientId, 0);
            BroadcastLobbyState();
        }

        public void StartClient(JoinAllocation joinAllocation)
        {
            if (NetworkManager.Singleton == null) return;
            _intentionalShutdown = false;
            ServerNotificationData.Instance?.ResetHostDisconnect();
            SilenceNetworkLogs();

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (transport != null)
                transport.SetRelayServerData(new RelayServerData(joinAllocation, "dtls"));

            if (NetworkManager.Singleton.NetworkConfig != null)
                NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;

            BindEventCallbacks();
            NetworkManager.Singleton.StartClient();
            BindMessageHandlers();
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
            DespawnAllPlayers();

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.ConnectionApprovalCallback = null;
                NetworkManager.Singleton.Shutdown();
            }
            _lobbyPlayers.Clear();
            _lastCancelledSessionVersion = 0;
            CharacterSessionData.Clear();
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
                _lobbyPlayers.Add(new PlayerLobbyState { ClientId = clientId, IsReady = false, PlayerName = string.Empty });

            int slotIndex = _lobbyPlayers.FindIndex(p => p.ClientId == clientId);
            if (slotIndex >= 0)
            {
                SpawnPlayerForClient(clientId, slotIndex);
            }

            BroadcastLobbyState();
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
                DespawnPlayerForClient(clientId);
                _lobbyPlayers.RemoveAll(p => p.ClientId == clientId);
                BroadcastLobbyState();
            }
            else if (!_intentionalShutdown && NetworkManager.Singleton != null &&
                     (clientId == NetworkManager.Singleton.LocalClientId || clientId == NetworkManager.ServerClientId))
            {
                OnDisconnected?.Invoke();
            }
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
                    p.CharacterIndex = characterIndex;
                    ApplyPlayerCharacter(p.ClientId, characterIndex);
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
            if (network == null || !network.IsServer || _isStarting || _lobbyPlayers.Count == 0 ||
                string.IsNullOrWhiteSpace(lobbyCode) || !GameplayLevelSelection.Prepare(level, mapId))
                return false;
            foreach (var player in _lobbyPlayers)
                if ((player.ClientId != NetworkManager.ServerClientId && !player.IsReady) ||
                    string.IsNullOrWhiteSpace(player.UserId) || string.IsNullOrWhiteSpace(player.PlayerName)) return false;

            _isStarting = true;
            _sessionInvalid = false;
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
                ApplyPlayerCharacter(player.ClientId, player.CharacterIndex);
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
                p.CharacterIndex = characterIndex;
                ApplyPlayerCharacter(senderId, characterIndex);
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
            GameplaySessionData.Clear();
            GameplayLevelSelection.Clear();
        }

        private void ApplyPlayerCharacter(ulong clientId, int characterIndex)
        {
            if (_spawnedPlayerObjects.TryGetValue(clientId, out var player) && player != null &&
                player.TryGetComponent<PlayerInputNetworkAdapter>(out var input))
                input.SetCharacterIndex(characterIndex);
        }

        private void SpawnPlayerForClient(ulong clientId, int slotIndex)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            if (_spawnedPlayerObjects.ContainsKey(clientId)) return;

            var prefab = NetworkManager.Singleton.NetworkConfig?.PlayerPrefab;
            if (prefab == null) return;

            Vector3 spawnPos = Vector3.zero;
            Quaternion spawnRot = Quaternion.identity;

            if (_spawnPoints != null && slotIndex >= 0 && slotIndex < _spawnPoints.Length && _spawnPoints[slotIndex] != null)
            {
                spawnPos = _spawnPoints[slotIndex].position;
                spawnRot = _spawnPoints[slotIndex].rotation;
            }

            var instance = Instantiate(prefab, spawnPos, spawnRot);

            var playerUi = instance.transform.Find("Player_UI");
            if (playerUi != null)
            {
                playerUi.gameObject.SetActive(false);
            }

            // In lobby, hide placeholder capsule renderers so they do not block 3D character models
            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = false;
            }

            if (instance.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
            }

            if (instance.TryGetComponent<NetworkObject>(out var netObj))
            {
                netObj.SpawnWithOwnership(clientId);
                _spawnedPlayerObjects[clientId] = netObj;
                var state = _lobbyPlayers.Find(p => p.ClientId == clientId);
                if (state != null) ApplyPlayerCharacter(clientId, state.CharacterIndex);
            }
        }

        private void DespawnPlayerForClient(ulong clientId)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            if (_spawnedPlayerObjects.TryGetValue(clientId, out var netObj))
            {
                if (netObj != null && netObj.IsSpawned)
                {
                    netObj.Despawn(true);
                }
                _spawnedPlayerObjects.Remove(clientId);
            }
        }

        private void DespawnAllPlayers()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            foreach (var kvp in _spawnedPlayerObjects)
            {
                if (kvp.Value != null && kvp.Value.IsSpawned)
                {
                    kvp.Value.Despawn(true);
                }
            }
            _spawnedPlayerObjects.Clear();
        }

        public void UpdateAllPlayers3DNames(List<PlayerLobbyState> players)
        {
            if (players == null) return;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                UpdatePlayer3DName(p.ClientId, p.PlayerName, i);
            }
        }

        public void UpdatePlayer3DName(ulong clientId, string playerName, int slotIndex = -1)
        {
            var netObjects = FindObjectsByType<NetworkObject>(FindObjectsSortMode.None);
            foreach (var no in netObjects)
            {
                if (no != null && no.IsSpawned && no.OwnerClientId == clientId)
                {
                    var playerUi = no.transform.Find("Player_UI");
                    if (playerUi != null)
                    {
                        playerUi.gameObject.SetActive(false);
                    }

                    if (no.TryGetComponent<Rigidbody>(out var rb))
                    {
                        rb.isKinematic = true;
                        rb.useGravity = false;
                    }

                    if (_spawnPoints != null && slotIndex >= 0 && slotIndex < _spawnPoints.Length && _spawnPoints[slotIndex] != null)
                    {
                        no.transform.position = _spawnPoints[slotIndex].position;
                        no.transform.rotation = _spawnPoints[slotIndex].rotation;
                    }
                    break;
                }
            }
        }
    }
}
