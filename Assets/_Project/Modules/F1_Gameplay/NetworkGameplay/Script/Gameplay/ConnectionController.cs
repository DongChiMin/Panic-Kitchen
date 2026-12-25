using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Data;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public partial class ConnectionController : NetworkBehaviour
    {
        [SerializeField] private ClientListEvent _onConnectedClientListChanged;
        [SerializeField] private ClientListEvent _onReadyClientListChanged;
        [SerializeField] private ClientEvent _onClientReady;
        [SerializeField] private LevelIntroEvent _onAllClientReady;
        [SerializeField] private LevelIntroEvent _onStartLevelIntro;
        [SerializeField] private GamePauseEvent _gamePauseEvent;

        // _clientIds = client đã load xong scene Gameplay. _readyClientIds dùng cùng nghĩa đó cho icon "đã vào" ở danh sách người chơi.
        NetworkList<ulong> _clientIds = new NetworkList<ulong>(writePerm: NetworkVariableWritePermission.Server);
        NetworkList<ulong> _readyClientIds = new NetworkList<ulong>(writePerm: NetworkVariableWritePermission.Server);
        // Số client đang kết nối (kể cả host) — mốc để biết ai còn chưa load xong.
        private readonly NetworkVariable<int> _expectedPlayers = new NetworkVariable<int>(0);

        private Coroutine _introRoutine;
        private bool _levelStarted;

        public static ConnectionController Instance { get; private set; }
        public int LoadedCount => _clientIds.Count;
        public int ExpectedCount => _expectedPlayers.Value;
        /// <summary>Bắn khi số người đã load hoặc số người cần chờ đổi (UI intro dùng để hiện "đang chờ" / nút Start của host).</summary>
        public static event System.Action OnLoadProgressChanged;

        // NetworkManager và các event asset sống qua scene. Component này nằm TRƯỚC NetworkObject trên GameObject nên khi đổi
        // scene Netcode không gọi OnNetworkDespawn cho nó → phải dọn cả ở OnDestroy. Sót lại thì controller đã hủy vẫn nhận
        // callback ngắt kết nối ở lobby sau, ném lỗi và chặn LobbyNetworkManager xóa người vừa thoát ("người chơi ảo").
        private NetworkManager _subscribedManager;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            _subscribedManager = NetworkManager;
            _subscribedManager.OnClientDisconnectCallback += OnClientDisconnected;
            _clientIds.OnListChanged += HandleClientListChanged;
            _readyClientIds.OnListChanged += HandleReadyClientListChanged;
            _expectedPlayers.OnValueChanged += HandleExpectedChanged;
            _onClientReady.Register(HandleClientReady);

            // Mọi người đã connect từ thời lobby nên OnClientConnectedCallback không fire lại
            // khi scene Gameplay spawn object này → mỗi peer tự report khi vào scene:
            // host add trực tiếp, client báo về server qua ServerRpc (id lấy từ sender thật).
            if (IsServer)
            {
                _subscribedManager.OnClientConnectedCallback += OnClientConnected;
                _expectedPlayers.Value = NetworkManager.ConnectedClients.Count;
                MarkLoaded(NetworkManager.LocalClientId);
            }
            else
            {
                ReportSceneLoadedServerRpc();
            }

            BeginPresentationLoading();

            // Giữ pause/loading cho tới khi mọi máy nhận đủ map và nhân vật.
            _introRoutine = StartCoroutine(RaiseLevelIntroNextFrame());
        }

        public override void OnNetworkDespawn()
        {
            EndPresentationLoading();
            if (_introRoutine != null)
            {
                StopCoroutine(_introRoutine);
                _introRoutine = null;
            }

            UnsubscribePersistentEvents();
            _clientIds.OnListChanged -= HandleClientListChanged;
            _readyClientIds.OnListChanged -= HandleReadyClientListChanged;
            _expectedPlayers.OnValueChanged -= HandleExpectedChanged;
        }

        private void UnsubscribePersistentEvents()
        {
            if (ReferenceEquals(Instance, this)) Instance = null;
            if (_subscribedManager != null)
            {
                _subscribedManager.OnClientDisconnectCallback -= OnClientDisconnected;
                _subscribedManager.OnClientConnectedCallback -= OnClientConnected;
            }
            _subscribedManager = null;
            if (_onClientReady != null) _onClientReady.Unregister(HandleClientReady);
        }

        public override void OnDestroy()
        {
            UnsubscribePersistentEvents();
            base.OnDestroy();
        }

        private void HandleExpectedChanged(int previous, int current) => OnLoadProgressChanged?.Invoke();

        private void OnClientConnected(ulong clientId)
        {
            if (IsServer && IsSpawned) _expectedPlayers.Value = NetworkManager.ConnectedClients.Count;
        }

        private void MarkLoaded(ulong clientId)
        {
            if (!_clientIds.Contains(clientId)) _clientIds.Add(clientId);
            if (!_readyClientIds.Contains(clientId)) _readyClientIds.Add(clientId);
        }

        private IEnumerator RaiseLevelIntroNextFrame()
        {
            yield return null;
            _gamePauseEvent.Raise();
            while (!IsPresentationReady) yield return null;
            _onStartLevelIntro.Raise();
        }

        [ServerRpc(RequireOwnership = false)]
        private void ReportSceneLoadedServerRpc(ServerRpcParams rpcParams = default)
        {
            ulong senderId = rpcParams.Receive.SenderClientId; // ID thật của người gọi, không thể giả mạo
            MarkLoaded(senderId);
            _expectedPlayers.Value = NetworkManager.ConnectedClients.Count;
        }

        void OnClientDisconnected(ulong clientId)
        {
            // Host rời trận: Shutdown dispose NetworkList trước rồi mới bắn callback này → đụng vào sẽ ném ObjectDisposedException.
            if (!IsServer || !IsSpawned || NetworkManager.ShutdownInProgress) return;

            try
            {
                _clientIds.Remove(clientId);
                // Gỡ khỏi list để count không bị kẹt khi có người rớt kết nối giữa chừng.
                _readyClientIds.Remove(clientId);
                _expectedPlayers.Value = NetworkManager.ConnectedClients.Count;
                HandlePresentationPeerDisconnected(clientId);
            }
            catch (System.Exception exception) when (exception is System.ObjectDisposedException || exception is System.NullReferenceException)
            {
                // Lúc Shutdown, Netcode dispose NetworkList trước khi bắn callback mà các cờ IsSpawned/ShutdownInProgress chưa kịp đổi.
                // Editor ném ObjectDisposedException, bản build ném NullReferenceException. Không để lọt ra ngoài vì sẽ chặn các listener sau.
            }
        }

        private void HandleClientListChanged(NetworkListEvent<ulong> changeEvent)
        {
            List<ulong> clientIds = new List<ulong>();
            foreach(var id in _clientIds)
            {
                clientIds.Add(id);
            }
            _onConnectedClientListChanged.Raise(clientIds);
            OnLoadProgressChanged?.Invoke();
        }

        private void HandleReadyClientListChanged(NetworkListEvent<ulong> changeEvent)
        {
            List<ulong> readyClientIds = new List<ulong>();
            foreach(var id in _readyClientIds)
            {
                readyClientIds.Add(id);
            }
            _onReadyClientListChanged.Raise(readyClientIds);
        }

        // Nút Start trên UI intro (chỉ host thấy) bắn ClientEvent này.
        private void HandleClientReady(ulong clientId)
        {
            StartLevelServerRpc();
        }

        [ServerRpc(RequireOwnership = false)]
        private void StartLevelServerRpc(ServerRpcParams rpcParams = default)
        {
            // Chỉ host được bắt đầu level, và chỉ khi mọi client đang kết nối đã load xong scene.
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId) return;
            if (_levelStarted || !IsPresentationReady || _clientIds.Count != NetworkManager.ConnectedClients.Count) return;

            _levelStarted = true;
            HandleAllClientReadyClientRpc();
        }

        [ClientRpc]
        private void HandleAllClientReadyClientRpc()
        {
            _onAllClientReady.Raise();
        }
    }
}
