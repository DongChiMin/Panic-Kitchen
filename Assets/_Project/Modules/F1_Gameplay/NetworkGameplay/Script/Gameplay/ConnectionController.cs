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

        NetworkList<ulong> _clientIds = new NetworkList<ulong>(writePerm: NetworkVariableWritePermission.Server);
        NetworkList<ulong> _readyClientIds = new NetworkList<ulong>(writePerm: NetworkVariableWritePermission.Server);

        public override void OnNetworkSpawn()
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
            _clientIds.OnListChanged += HandleClientListChanged;
            _readyClientIds.OnListChanged += HandleReadyClientListChanged;
            _onClientReady.Register(HandleClientReady);
        }

        public override void OnNetworkDespawn()
        {
            if (NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            _clientIds.OnListChanged -= HandleClientListChanged;
            _readyClientIds.OnListChanged -= HandleReadyClientListChanged;
            _onClientReady.Unregister(HandleClientReady);
        }

        void OnClientConnected(ulong clientId)
        {
            if(!IsServer) return;

            _clientIds.Add(clientId);
        }

        void OnClientDisconnected(ulong clientId)
        {
            if(!IsServer) return;

            _clientIds.Remove(clientId);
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

            if (_readyClientIds.Count == _clientIds.Count)
            {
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
