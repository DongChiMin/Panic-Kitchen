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
       private NetworkVariable<int> _currentScore;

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

        private void Start()
        {
            _currentScore = new NetworkVariable<int>(0);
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

