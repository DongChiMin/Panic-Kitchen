using PanicKitchen.Network.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// Các lệnh cheat hỗ trợ debug. Chỉ server/host gọi được và chỉ hoạt động ở Editor / Development Build
    /// (Debug.isDebugBuild) — build release bỏ qua mọi lệnh. Gắn cùng GameObject có NetworkObject (LevelEndController).
    /// </summary>
    public class CheatController : NetworkBehaviour
    {
        /// <summary>Cheat chỉ khả dụng trên host/server của bản debug.</summary>
        public static bool IsAvailable => Debug.isDebugBuild && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

        public void AddScore(int amount)
        {
            if (!IsAvailable || ScoreManager.Instance == null) return;
            ScoreManager.Instance.Server_AddScore(amount);
        }

        public void SpawnOrder()
        {
            if (!IsAvailable || OrderManager.Instance == null) return;
            OrderManager.Instance.Server_SpawnOrder();
        }

        /// <summary>Tua nhanh đồng hồ level trên mọi máy (đồng hồ chạy local theo server time nên phải báo cho từng máy).</summary>
        public void SkipTime(float seconds)
        {
            if (!IsAvailable || !IsSpawned) return;
            SkipTimeClientRpc(seconds);
        }

        /// <summary>Kết thúc level ngay: tua quá tổng thời gian để luồng hết giờ → màn tổng kết chạy như bình thường.</summary>
        public void EndLevel() => SkipTime(100000f);

        /// <summary>Hoàn thành đơn cũ nhất ngay (như giao đúng món, cộng điểm).</summary>
        public void CompleteOldestOrder()
        {
            if (!IsAvailable || OrderManager.Instance == null) return;
            OrderManager.Instance.Server_CompleteOldestOrder();
        }

        /// <summary>Đặt hệ số cheat (tốc độ chạy, tốc độ chặt, bỏ cooldown dash) trên mọi máy.</summary>
        public void SetModifiers(float moveSpeed, float chopSpeed, bool noDashCooldown)
        {
            if (!IsAvailable || !IsSpawned) return;
            SetModifiersClientRpc(moveSpeed, chopSpeed, noDashCooldown);
        }

        [ClientRpc]
        private void SetModifiersClientRpc(float moveSpeed, float chopSpeed, bool noDashCooldown)
        {
            DongChiMin.Shared.Cheats.GameplayCheatModifiers.MoveSpeedMultiplier = moveSpeed;
            DongChiMin.Shared.Cheats.GameplayCheatModifiers.ChopSpeedMultiplier = chopSpeed;
            DongChiMin.Shared.Cheats.GameplayCheatModifiers.NoDashCooldown = noDashCooldown;
        }

        public override void OnNetworkDespawn()
        {
            // Rời ván / đổi level: trả hệ số cheat về mặc định để không dính sang ván sau.
            DongChiMin.Shared.Cheats.GameplayCheatModifiers.Reset();
            base.OnNetworkDespawn();
        }

        [ClientRpc]
        private void SkipTimeClientRpc(float seconds)
        {
            var timer = FindFirstObjectByType<LevelTimerUIController>();
            if (timer != null) timer.Cheat_SkipTime(seconds);
        }
    }
}
