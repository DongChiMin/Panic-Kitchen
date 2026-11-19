using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public partial class ConnectionController
    {
        private readonly NetworkVariable<bool> _presentationReady = new NetworkVariable<bool>(false);
        private readonly HashSet<ulong> _presentationPeers = new HashSet<ulong>();
        private Coroutine _manifestRoutine;
        private Coroutine _receiveManifestRoutine;
        private bool _manifestSent;
        private bool _localPresentationReady;

        /// <summary>Mọi máy đã nhận đủ map, đồ đặt sẵn và nhân vật của ván này.</summary>
        public bool IsPresentationReady => _localPresentationReady && _presentationReady.Value;

        private void BeginPresentationLoading()
        {
            _presentationReady.OnValueChanged += HandlePresentationReadyChanged;
            if (IsServer) _manifestRoutine = StartCoroutine(SendPresentationManifestWhenReady());
        }

        private void EndPresentationLoading()
        {
            _presentationReady.OnValueChanged -= HandlePresentationReadyChanged;
            if (_manifestRoutine != null) StopCoroutine(_manifestRoutine);
            if (_receiveManifestRoutine != null) StopCoroutine(_receiveManifestRoutine);
            _manifestRoutine = null;
            _receiveManifestRoutine = null;
            _presentationPeers.Clear();
            _localPresentationReady = false;
        }

        private void HandlePresentationReadyChanged(bool previous, bool current)
        {
            OnLoadProgressChanged?.Invoke();
        }

        private bool HasSpawnedPresentation()
        {
            if (!LevelLoader.IsCurrentLevelReady) return false;
            if (NetworkItemSpawner.Instance != null && NetworkItemSpawner.Instance.HasPendingRegistrations) return false;

            LevelSO level = GameplayLevelSelection.Resolve(null);
            int required = level != null ? Mathf.Clamp(level.requiredPlayers, 1, PlayerSpawnPoint.MaxPoints) : 1;
            int expected = Mathf.Max(required, NetworkManager.ConnectedClients.Count);
            int count = 0;
            foreach (NetworkObject obj in NetworkManager.SpawnManager.SpawnedObjectsList)
                if (obj != null && obj.gameObject.scene == gameObject.scene &&
                    obj.TryGetComponent<PlayerInputNetworkAdapter>(out _)) count++;
            return count >= expected;
        }

        private IEnumerator SendPresentationManifestWhenReady()
        {
            // Hai frame ổn định để coroutine đăng ký pool/đặt nồi, đĩa ban đầu chạy xong.
            int stableFrames = 0;
            while (stableFrames < 2)
            {
                yield return null;
                stableFrames = HasSpawnedPresentation() ? stableFrames + 1 : 0;
            }

            var ids = new List<ulong>();
            foreach (NetworkObject obj in NetworkManager.SpawnManager.SpawnedObjectsList)
                if (obj != null && obj.gameObject.scene == gameObject.scene) ids.Add(obj.NetworkObjectId);

            _manifestSent = true;
            PreparePresentationClientRpc(ids.ToArray());
            _manifestRoutine = null;
        }

        [ClientRpc]
        private void PreparePresentationClientRpc(ulong[] objectIds)
        {
            if (_receiveManifestRoutine != null) StopCoroutine(_receiveManifestRoutine);
            _receiveManifestRoutine = StartCoroutine(WaitForPresentationObjects(objectIds));
        }

        private IEnumerator WaitForPresentationObjects(ulong[] objectIds)
        {
            // RPC đến không có nghĩa các CreateObjectMessage/NetworkTransform đã được áp dụng.
            // Kiểm tra chính NetworkObjectId của ván này, không suy đoán bằng số lượng object.
            while (true)
            {
                bool complete = true;
                foreach (ulong id in objectIds)
                {
                    if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out NetworkObject obj) || !obj.IsSpawned)
                    {
                        complete = false;
                        break;
                    }
                }
                if (complete) break;
                yield return null;
            }

            // Cho Start/skin/camera có một frame cập nhật trước khi bắt đầu fade màn che.
            yield return null;
            _localPresentationReady = true;
            ReportPresentationReadyServerRpc();
            _receiveManifestRoutine = null;
        }

        [ServerRpc(RequireOwnership = false)]
        private void ReportPresentationReadyServerRpc(ServerRpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (!_manifestSent || !NetworkManager.ConnectedClients.ContainsKey(sender)) return;
            _presentationPeers.Add(sender);
            TryCompletePresentation();
        }

        private void HandlePresentationPeerDisconnected(ulong clientId)
        {
            _presentationPeers.Remove(clientId);
            TryCompletePresentation();
        }

        private void TryCompletePresentation()
        {
            if (!IsServer || !_manifestSent || _presentationReady.Value) return;
            foreach (ulong id in NetworkManager.ConnectedClientsIds)
                if (!_presentationPeers.Contains(id)) return;
            _presentationReady.Value = true;
        }
    }
}
