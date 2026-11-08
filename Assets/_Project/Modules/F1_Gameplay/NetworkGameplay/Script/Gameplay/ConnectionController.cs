using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Data;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class ConnectionController : NetworkBehaviour
    {
        [SerializeField] private ClientListEvent _onConnectedClientListChanged;
        [SerializeField] private ClientListEvent _onReadyClientListChanged;
        [SerializeField] private ClientEvent _onClientReady;
        [SerializeField] private LevelIntroEvent _onAllClientReady;
        [SerializeField] private LevelIntroEvent _onStartLevelIntro;
        [SerializeField] private GamePauseEvent _gamePauseEvent;

        NetworkList<ulong> _clientIds = new NetworkList<ulong>(writePerm: NetworkVariableWritePermission.Server);
        NetworkList<ulong> _readyClientIds = new NetworkList<ulong>(writePerm: NetworkVariableWritePermission.Server);

        private Coroutine _introRoutine;
        private bool _allReadyAnnounced;

        public override void OnNetworkSpawn()
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
            _clientIds.OnListChanged += HandleClientListChanged;
            _readyClientIds.OnListChanged += HandleReadyClientListChanged;
            _onClientReady.Register(HandleClientReady);

            // Mọi người đã connect từ thời lobby nên OnClientConnectedCallback không fire lại
            // khi scene Gameplay spawn object này → mỗi peer tự report khi vào scene:
            // host add trực tiếp, client báo về server qua ServerRpc (id lấy từ sender thật).
            if (IsServer)
            {
                if (!_clientIds.Contains(NetworkManager.LocalClientId))
                    _clientIds.Add(NetworkManager.LocalClientId);
            }
            else
            {
                ReportSceneLoadedServerRpc();
            }

            // Đợi 1 frame cho các panel UI trong scene đăng ký listener xong (OnEnable) rồi mới mở intro.
            _introRoutine = StartCoroutine(RaiseLevelIntroNextFrame());
        }

        public override void OnNetworkDespawn()
        {
            if (_introRoutine != null)
            {
                StopCoroutine(_introRoutine);
                _introRoutine = null;
            }

            if (NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            _clientIds.OnListChanged -= HandleClientListChanged;
            _readyClientIds.OnListChanged -= HandleReadyClientListChanged;
            _onClientReady.Unregister(HandleClientReady);
        }

        private IEnumerator RaiseLevelIntroNextFrame()
        {
            yield return null;
            _onStartLevelIntro.Raise();
            _gamePauseEvent.Raise();
        }

        [ServerRpc(RequireOwnership = false)]
        private void ReportSceneLoadedServerRpc(ServerRpcParams rpcParams = default)
        {
            ulong senderId = rpcParams.Receive.SenderClientId; // ID thật của người gọi, không thể giả mạo
            if (!_clientIds.Contains(senderId))
                _clientIds.Add(senderId);

            // Client có thể report sau khi người khác đã ready → re-check all-ready.
            CheckAllClientReady();
        }

        void OnClientDisconnected(ulong clientId)
        {
            // Host rời trận: Shutdown dispose NetworkList trước rồi mới bắn callback này → đụng vào sẽ ném ObjectDisposedException.
            if (!IsServer || !IsSpawned || NetworkManager.ShutdownInProgress) return;

            try
            {
                _clientIds.Remove(clientId);
                // Gỡ khỏi list ready để count không bị kẹt khi có người rớt kết nối giữa chừng.
                _readyClientIds.Remove(clientId);
            }
            catch (System.ObjectDisposedException)
            {
                return; // shortcut: lúc Shutdown, Netcode dispose NetworkList trước khi bắn callback mà các cờ IsSpawned/ShutdownInProgress chưa kịp đổi
            }
            CheckAllClientReady();
        }

        private void HandleClientListChanged(NetworkListEvent<ulong> changeEvent)
        {
            List<ulong> clientIds = new List<ulong>();
            foreach(var id in _clientIds)
            {
                clientIds.Add(id);
            }
            _onConnectedClientListChanged.Raise(clientIds);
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

        private void HandleClientReady(ulong clientId)
        {
            //Cả client cũng có thể gọi
            SetReadyServerRpc();
        }

        [ServerRpc(RequireOwnership = false)]
        private void SetReadyServerRpc(ServerRpcParams rpcParams = default)
        {
            ulong senderId = rpcParams.Receive.SenderClientId; // ID thật của người gọi, không thể giả mạo
            if (!_readyClientIds.Contains(senderId))
                _readyClientIds.Add(senderId);

            CheckAllClientReady();
        }

        private void CheckAllClientReady()
        {
            // Chỉ kết luận all-ready khi mọi client thật sự connect (ConnectedClients) đã report
            // vào scene. Nếu host ready sớm trong lúc client chưa load xong scene thì count chưa khớp,
            // event sẽ được re-check khi client report muộn (ReportSceneLoadedServerRpc).
            if (!IsServer || _allReadyAnnounced) return;
            if (_clientIds.Count == NetworkManager.ConnectedClients.Count && _readyClientIds.Count == _clientIds.Count)
            {
                _allReadyAnnounced = true;
                HandleAllClientReadyClientRpc();
            }
        }

        [ClientRpc]
        private void HandleAllClientReadyClientRpc()
        {
            _onAllClientReady.Raise();
        }
    }
}
