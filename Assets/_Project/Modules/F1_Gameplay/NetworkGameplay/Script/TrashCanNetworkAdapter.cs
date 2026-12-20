using PanicKitchen.Core;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class TrashCanNetworkAdapter : NetworkBehaviour
    {
        [SerializeField] private TrashCan _trashCan;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _trashCan.ItemReceived += OnItemReceived;
            _trashCan.SetNetworkId(NetworkObjectId);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _trashCan.ItemReceived -= OnItemReceived;
        }

        private void OnItemReceived(IHoldable holdable)
        {
            GameObject obj = holdable.GetTransform().gameObject;
            NetworkItemSpawner.Instance.Server_DespawnItem(obj);
            PlayTrashClientRpc();
        }

        /// <summary>Đổ bỏ món/nguyên liệu từ đĩa hoặc nồi đang cầm vào thùng (không đi qua ItemReceived) — server gọi, mọi máy nghe.</summary>
        public void Server_NotifyContentsTrashed() => PlayTrashClientRpc();

        // ItemReceived chỉ chạy ở server → báo mọi máy (kể cả host) phát âm vứt rác
        [ClientRpc]
        private void PlayTrashClientRpc()
        {
            PanicKitchen.Feel.GameFeelEvents.Raise(PanicKitchen.Feel.FeelEvent.TrashItem, transform.position, (int)NetworkObjectId);
        }
    }
}