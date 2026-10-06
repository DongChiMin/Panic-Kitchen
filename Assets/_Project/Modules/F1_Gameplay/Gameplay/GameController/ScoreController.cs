using PanicKitchen.Core;
using UnityEngine;
using PanicKitchen.Network.Gameplay;
using PanicKitchen.Item;
using System.Collections.Generic;
using System;

namespace PanicKitchen.Gameplay
{
    public class ScoreController : Singleton<ScoreController>
    {
       public Action<int> OnScoreChanged;
       private int _currentScore;

        void OnEnable()
        {
            OrderController.Instance.OnCorrectOrderDelivered += HandleCorrectOrderDelivered;
        }

        void OnDisable()
        {
            OrderController.Instance.OnCorrectOrderDelivered -= HandleCorrectOrderDelivered;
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

