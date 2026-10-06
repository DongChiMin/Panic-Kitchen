using PanicKitchen.Core;
using UnityEngine;
using PanicKitchen.Network.Gameplay;
using PanicKitchen.Item;
using System.Collections.Generic;
using System;

namespace PanicKitchen.Gameplay
{
    public class ScoreManager : Singleton<ScoreManager>
    {
       public Action<int> OnScoreChanged;
       private int _currentScore;

        void OnEnable()
        {
            OrderManager.Instance.OnCorrectOrderDelivered += HandleCorrectOrderDelivered;
        }

        void OnDisable()
        {
            OrderManager.Instance.OnCorrectOrderDelivered -= HandleCorrectOrderDelivered;
        }

        private void Start()
        {
            _currentScore = 0;
        }

        private void HandleCorrectOrderDelivered(DishSO dish)
        {
            _currentScore += dish.BaseScore;
            OnScoreChanged?.Invoke(_currentScore);
        }
    }
}

