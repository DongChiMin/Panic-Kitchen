using PanicKitchen.Core;
using UnityEngine;
using PanicKitchen.Network.Gameplay;
using PanicKitchen.Item;
using System.Collections.Generic;
using System;
using Unity.Netcode;

namespace PanicKitchen.Network.Gameplay
{
    public class ScoreManager : NetworkBehaviour
    {
        public static ScoreManager Instance { get; private set; }

       public Action<int> OnScoreChanged;
       /// <summary>Tổng điểm hiện tại (NetworkVariable, đã đồng bộ mọi máy).</summary>
       public int CurrentScore => _currentScore.Value;
       // NetworkVariables must exist before NetworkBehaviour initialization. Creating this
       // in Start is too late and prevents every NetworkObject (including Player) from spawning.
       private readonly NetworkVariable<int> _currentScore = new NetworkVariable<int>(0);

        void Awake()
        {
            if(Instance != null && Instance != this)
            {
                Destroy(this.gameObject);
            }
            else
            {
                Instance = this;
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            OrderManager.Instance.OnCorrectOrderDelivered += HandleCorrectOrderDelivered;
            _currentScore.OnValueChanged += HandleCurrentScoreChange;

            OnScoreChanged?.Invoke(_currentScore.Value);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            OrderManager.Instance.OnCorrectOrderDelivered -= HandleCorrectOrderDelivered;
            _currentScore.OnValueChanged -= HandleCurrentScoreChange;
        }

        /// <summary>Điểm cộng trực tiếp ngoài đơn hàng (cheat/debug), chỉ server giữ — để màn tổng kết tách riêng khỏi điểm món giao.</summary>
        public int BonusScore { get; private set; }

        /// <summary>Cộng điểm trực tiếp (server). Dùng cho cheat/debug.</summary>
        public void Server_AddScore(int amount)
        {
            if (!IsServer) return;
            BonusScore += amount;
            _currentScore.Value += amount;
        }

        /// <summary>Trừ điểm phạt (server), không bao giờ xuống dưới 0. Gọi một lần cho mỗi đơn quá hạn / lần giao sai nên nhiều đơn
        /// hết hạn cùng frame vẫn được trừ lần lượt. Trả về số điểm THỰC trừ (ít hơn amount khi điểm sắp chạm 0)
        /// để màn tổng kết cộng các dòng ra đúng Total.</summary>
        public int Server_ApplyPenalty(int amount)
        {
            if (!IsServer || !IsSpawned || amount <= 0) return 0;
            int deducted = Mathf.Min(amount, Mathf.Max(0, _currentScore.Value));
            _currentScore.Value -= deducted;
            return deducted;
        }

        private void HandleCorrectOrderDelivered(DishSO dish)
        {
            if(IsServer)
            _currentScore.Value += dish.BaseScore;
        }

        private void HandleCurrentScoreChange(int previousValue, int newValue)
        {
            OnScoreChanged?.Invoke(newValue);
        }
    }
}

