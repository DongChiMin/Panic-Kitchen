using System;
using System.Collections.Generic;
using PanicKitchen.Data;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.UI
{
    public class PlayerLobbyState
    {
        public ulong  ClientId;
        public bool   IsReady;
        public int    CharacterIndex;
        public string PlayerName;
    }

    public sealed class LobbyNetworkManager : MonoBehaviour
    {
        public static LobbyNetworkManager Instance { get; private set; }

        public event Action<List<PlayerLobbyState>> OnPlayerListChanged;
        public event Action                         OnDisconnected;
        public event Action                         OnHostStartGame;

        private readonly List<PlayerLobbyState> _lobbyPlayers = new List<PlayerLobbyState>();
        private bool _callbacksBound = false;

        public IReadOnlyList<PlayerLobbyState> LobbyPlayers => _lobbyPlayers;
        public bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UnbindNetworkCallbacks();
        }

        public void StartHost()
        {
            if (NetworkManager.Singleton == null) return;

            var transport = NetworkManager.Singleton.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
            if (transport != null)
                transport.SetConnectionData("0.0.0.0", 7777, "0.0.0.0");

            NetworkManager.Singleton.ConnectionApprovalCallback = ApprovalCheck;
            NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
            BindEventCallbacks();
            NetworkManager.Singleton.StartHost();
            BindMessageHandlers();
        }

        public void StartClient()
        {
            if (NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;

            var transport = NetworkManager.Singleton.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
            if (transport != null)
            {
                string lobbyCode = RoomData.Instance != null ? RoomData.Instance.LobbyCode : "127.0.0.1";
                string ipAddress = RoomData.DecodeLobbyCodeToIP(lobbyCode);
                transport.SetConnectionData(ipAddress, 7777);
            }

            BindEventCallbacks();
            NetworkManager.Singleton.StartClient();
            BindMessageHandlers();
        }

        /// <summary>
        /// Dùng cho client đã kết nối sẵn (qua JoinLobbyController) khi vào Lobby Scene.
        /// Chỉ rebind message handlers — không gọi StartClient lần 2.
        /// </summary>
        public void RebindMessageHandlers()
        {
            BindEventCallbacks();
            BindMessageHandlers();
        }

        public void Shutdown()
        {
            UnbindNetworkCallbacks();
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.ConnectionApprovalCallback = null;
                NetworkManager.Singleton.Shutdown();
            }
            _lobbyPlayers.Clear();
        }



        // --- Custom Message IDs ---
        private const byte MSG_READY_STATE_CLIENT_TO_SERVER  = 1;
        private const byte MSG_SYNC_PLAYERS_SERVER_TO_CLIENT = 2;
        private const byte MSG_START_GAME                    = 3;
        private const byte MSG_PLAYER_INFO_CLIENT_TO_SERVER  = 4;
        private const byte MSG_CHARACTER_CLIENT_TO_SERVER = 5;

        /// <summary>Event callbacks — an toàn gọi TRƯỚC StartHost/StartClient.</summary>
        private void BindEventCallbacks()
        {
            if (NetworkManager.Singleton == null || _callbacksBound) return;
            _callbacksBound = true;
            NetworkManager.Singleton.OnClientConnectedCallback  += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
            NetworkManager.Singleton.OnTransportFailure         += OnTransportFailure;
        }

        /// <summary>Message handlers — phải gọi SAU StartHost/StartClient (CustomMessagingManager chỉ sẵn sàng sau khi network start).</summary>
        private void BindMessageHandlers()
        {
            if (NetworkManager.Singleton?.CustomMessagingManager == null) return;
            LevelSelectionSession.EnsureCreated();
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_CHARACTER_CLIENT_TO_SERVER), OnReceiveCharacterFromClient);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_READY_STATE_CLIENT_TO_SERVER),  OnReceiveReadyStateFromClient);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_SYNC_PLAYERS_SERVER_TO_CLIENT), OnReceiveSyncFromServer);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_START_GAME),                    OnReceiveStartGameFromServer);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(nameof(MSG_PLAYER_INFO_CLIENT_TO_SERVER),  OnReceivePlayerInfoFromClient);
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
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_CHARACTER_CLIENT_TO_SERVER));
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_READY_STATE_CLIENT_TO_SERVER));
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_SYNC_PLAYERS_SERVER_TO_CLIENT));
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_START_GAME));
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(nameof(MSG_PLAYER_INFO_CLIENT_TO_SERVER));
            }
        }

        private void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            if (LevelSelectionSession.Instance != null && LevelSelectionSession.Instance.HasStarted)
            {
                response.Approved = false;
                response.Reason = "The room has already started.";
                return;
            }
            if (_lobbyPlayers.Count >= 4)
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

            BroadcastLobbyState();
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton.IsServer)
            {
                _lobbyPlayers.RemoveAll(p => p.ClientId == clientId);
                BroadcastLobbyState();
            }
            else if (clientId == NetworkManager.Singleton.LocalClientId || clientId == NetworkManager.ServerClientId)
            {
                OnDisconnected?.Invoke();
            }
        }

        private void OnTransportFailure() => OnDisconnected?.Invoke();

        // --- Client Actions ---

        public void SendCharacterSelection(int characterIndex)
        {
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsConnectedClient || characterIndex < 0
                || characterIndex >= GameFlowManager.CharacterCount) return;
            if (network.IsServer)
                SetCharacter(network.LocalClientId, characterIndex);
            else
            {
                using var writer = new FastBufferWriter(sizeof(int), Allocator.Temp);
                writer.WriteValueSafe(characterIndex);
                network.CustomMessagingManager.SendNamedMessage(nameof(MSG_CHARACTER_CLIENT_TO_SERVER),
                    NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        private void OnReceiveCharacterFromClient(ulong senderId, FastBufferReader payload)
        {
            if (!IsHost || !payload.TryBeginRead(sizeof(int))) return;
            payload.ReadValueSafe(out int index);
            SetCharacter(senderId, index);
        }

        private void SetCharacter(ulong clientId, int index)
        {
            if (index < 0 || index >= GameFlowManager.CharacterCount) return;
            var player = _lobbyPlayers.Find(p => p.ClientId == clientId);
            if (player == null || player.CharacterIndex == index) return;
            player.CharacterIndex = index;
            player.IsReady = false;
            BroadcastLobbyState();
        }

        public void SendReadyState(bool isReady)
        {
            if (NetworkManager.Singleton == null) return;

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

        /// <summary>
        /// Gửi tên người chơi lên server để broadcast cho toàn lobby.
        /// Gọi sau khi kết nối thành công.
        /// </summary>
        public void SendPlayerInfo(string playerName)
        {
            if (NetworkManager.Singleton == null) return;

            if (NetworkManager.Singleton.IsServer)
            {
                var p = _lobbyPlayers.Find(x => x.ClientId == NetworkManager.Singleton.LocalClientId);
                if (p != null) p.PlayerName = playerName;
                BroadcastLobbyState();
            }
            else
            {
                if (NetworkManager.Singleton.CustomMessagingManager == null || !NetworkManager.Singleton.IsConnectedClient)
                    return;

                using FastBufferWriter writer = new FastBufferWriter(FixedString64Bytes.UTF8MaxLengthInBytes + 2, Allocator.Temp);
                writer.WriteValueSafe(new FixedString64Bytes(playerName));
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(nameof(MSG_PLAYER_INFO_CLIENT_TO_SERVER), NetworkManager.ServerClientId, writer);
            }
        }

        public void NotifyStartGame()
        {
            if (!NetworkManager.Singleton.IsServer) return;
            using FastBufferWriter writer = new FastBufferWriter(0, Allocator.Temp);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(nameof(MSG_START_GAME), writer);
        }

        // --- Message Handlers ---

        private void OnReceiveReadyStateFromClient(ulong senderId, FastBufferReader messagePayload)
        {
            if (!NetworkManager.Singleton.IsServer) return;

            messagePayload.ReadValueSafe(out bool isReady);
            var p = _lobbyPlayers.Find(x => x.ClientId == senderId);
            if (p != null) { p.IsReady = isReady; BroadcastLobbyState(); }
        }

        private void OnReceivePlayerInfoFromClient(ulong senderId, FastBufferReader messagePayload)
        {
            if (!NetworkManager.Singleton.IsServer) return;

            messagePayload.ReadValueSafe(out FixedString64Bytes nameFixed);
            var p = _lobbyPlayers.Find(x => x.ClientId == senderId);
            if (p != null) { p.PlayerName = nameFixed.ToString(); BroadcastLobbyState(); }
        }

        // Buffer: 4 (count) + per player: 8 (clientId) + 1 (isReady) + 4 (charIdx) + 66 (FixedString64) = 4 + n*79
        private void BroadcastLobbyState()
        {
            int bufferSize = 4 + _lobbyPlayers.Count * 79;
            using FastBufferWriter writer = new FastBufferWriter(bufferSize, Allocator.Temp);
            writer.WriteValueSafe((int)_lobbyPlayers.Count);
            foreach (var p in _lobbyPlayers)
            {
                writer.WriteValueSafe(p.ClientId);
                writer.WriteValueSafe(p.IsReady);
                writer.WriteValueSafe(p.CharacterIndex);
                writer.WriteValueSafe(new FixedString64Bytes(p.PlayerName ?? string.Empty));
            }
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(nameof(MSG_SYNC_PLAYERS_SERVER_TO_CLIENT), writer);

            OnPlayerListChanged?.Invoke(new List<PlayerLobbyState>(_lobbyPlayers));
        }

        private void OnReceiveSyncFromServer(ulong senderId, FastBufferReader messagePayload)
        {
            if (NetworkManager.Singleton.IsServer || senderId != NetworkManager.ServerClientId) return;

            messagePayload.ReadValueSafe(out int count);
            _lobbyPlayers.Clear();
            for (int i = 0; i < count; i++)
            {
                messagePayload.ReadValueSafe(out ulong clientId);
                messagePayload.ReadValueSafe(out bool isReady);
                messagePayload.ReadValueSafe(out int charIdx);
                messagePayload.ReadValueSafe(out FixedString64Bytes nameFixed);
                _lobbyPlayers.Add(new PlayerLobbyState
                {
                    ClientId       = clientId,
                    IsReady        = isReady,
                    CharacterIndex = charIdx,
                    PlayerName     = nameFixed.ToString()
                });
            }
            OnPlayerListChanged?.Invoke(new List<PlayerLobbyState>(_lobbyPlayers));
        }

        private void OnReceiveStartGameFromServer(ulong senderId, FastBufferReader messagePayload)
        {
            OnHostStartGame?.Invoke();
        }
    }
}
