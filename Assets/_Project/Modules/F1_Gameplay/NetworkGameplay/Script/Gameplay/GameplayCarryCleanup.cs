using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Nhân vật gameplay được tái sử dụng khi Retry / Next Level / Select Level (NGO giữ player object qua scene load),
    /// và đồ đang cầm là con của player nên cũng "đi theo" sang level mới. Server gọi hàm này ngay trước khi load scene
    /// để thả + thu hồi mọi đồ đang cầm và reset trạng thái Carry.
    /// </summary>
    public static class GameplayCarryCleanup
    {
        public static void Server_ReleaseAllCarriedItems()
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return;

            var players = Object.FindObjectsByType<PlayerActionNetworkAdapter>(FindObjectsSortMode.None);
            foreach (PlayerActionNetworkAdapter player in players)
            {
                if (player == null) continue;
                var item = player.CarryingItem;
                if (item != null)
                {
                    GameObject itemObject = item.GetTransform() != null ? item.GetTransform().gameObject : null;
                    item.Server_OnDropped();
                    player.Server_DropItem();
                    if (itemObject != null && NetworkItemSpawner.Instance != null)
                        NetworkItemSpawner.Instance.Server_DespawnItem(itemObject);
                }

                if (player.TryGetComponent(out PlayerInputNetworkAdapter input) && input.IsSpawned)
                    input._isCarrying.Value = false;
            }
        }
    }
}
