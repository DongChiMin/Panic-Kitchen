using DongChiMin.Shared;
using Unity.Netcode;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Số người chơi THẬT của ván hiện tại (không tính nhân vật phụ khi một người điều khiển nhiều nhân vật).
    /// Lấy từ session snapshot đã đồng bộ cho mọi máy, nên HUD / server / màn tổng kết tính cùng một mốc sao.
    /// </summary>
    public static class SessionPlayerCount
    {
        public static int Current
        {
            get
            {
                var players = GameplaySessionData.Snapshot?.Players;
                if (players != null && players.Length > 0) return players.Length;

                // Không đi qua lobby (test thẳng scene Gameplay): server đếm kết nối, client coi như 1.
                var network = NetworkManager.Singleton;
                if (network != null && network.IsServer && network.ConnectedClientsIds != null)
                    return UnityEngine.Mathf.Max(1, network.ConnectedClientsIds.Count);
                return 1;
            }
        }
    }
}
