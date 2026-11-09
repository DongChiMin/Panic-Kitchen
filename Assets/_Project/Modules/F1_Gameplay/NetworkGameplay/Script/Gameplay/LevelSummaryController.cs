using PanicKitchen.Data;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Server thu thập kết quả khi hết giờ, tính sao theo LevelSO, broadcast qua ClientRpc.
    /// UI chỉ cần nghe LevelSummaryEvent là có data sẵn để chạy hiệu ứng.
    /// </summary>
    public class LevelSummaryController : NetworkBehaviour
    {
        public static LevelSummaryController Instance { get; private set; }

        [Tooltip("Event local bắn ra khi kết quả tổng kết đã sẵn sàng trên máy này.")]
        [SerializeField] private LevelSummaryEvent _onSummaryReady;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            if (Instance == this) Instance = null;
        }

        /// <summary>Host gọi khi đồng hồ về 0 để tổng hợp và broadcast kết quả.</summary>
        public void Server_BuildAndBroadcast()
        {
            if (!IsServer) return;

            LevelSummaryResult result = BuildResult();
            BroadcastResultClientRpc(result);
            // Host cũng là client nên nhận luôn qua Rpc, không raise trực tiếp ở đây.
        }

        private LevelSummaryResult BuildResult()
        {
            OrderManager orderManager = OrderManager.Instance;
            ScoreManager scoreManager = ScoreManager.Instance;

            int delivered = orderManager != null ? orderManager.CompletedOrderCount : 0;
            int missed = orderManager != null ? orderManager.MissedOrderCount : 0;
            int deliveredScore = orderManager != null ? orderManager.CompletedOrderScore : 0;
            int total = scoreManager != null ? scoreManager.CurrentScore : deliveredScore;
            const int tips = 0; // chưa có hệ thống tip

            LevelSummaryResult result = new LevelSummaryResult
            {
                DeliveredCount = delivered,
                DeliveredScore = deliveredScore,
                MissedCount = missed,
                // Phần chênh giữa điểm thực và điểm món giao = phạt (âm) — sau này trừ điểm khi lỡ đơn thì dòng Missed tự hiện số âm.
                MissedScore = total - deliveredScore - tips,
                Tips = tips,
                Total = total,
            };
            result.StarCount = CountStars(result.Total);
            return result;
        }

        private int CountStars(int total)
        {
            LevelSO level = GameplayLevelSelection.Resolve(null);
            if (level == null) return 0;
            if (total >= level.threeStarScore) return 3;
            if (total >= level.twoStarScore) return 2;
            if (total >= level.oneStarScore) return 1;
            return 0;
        }

        [ClientRpc]
        private void BroadcastResultClientRpc(LevelSummaryResult result)
        {
            _onSummaryReady.Raise(result);
            // Mỗi máy tự báo kết quả của mình cho lớp menu/backend (assembly gameplay không gọi được API trực tiếp).
            OnSummaryReceived?.Invoke(result);
        }

        public static event System.Action<LevelSummaryResult> OnSummaryReceived;
    }
}
