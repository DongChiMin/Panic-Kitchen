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
            DeliveryCounterNetworkAdapter.Instance.OnPlateDelivered += HandlePlateDelivered;
        }

        void OnDisable()
        {
            DeliveryCounterNetworkAdapter.Instance.OnPlateDelivered -= HandlePlateDelivered;
        }

        private void Start()
        {
            _currentScore = 0;
        }

        private void HandlePlateDelivered(PlateNetworkAdapter plateAdapter)
        {
            DishSO deliveredDish = plateAdapter.MatchingRecipe;
            List<IngredientRequirement> deliveredIngredients = plateAdapter.CarryingItems;

            if (deliveredDish != null && deliveredDish.IsContainAll(deliveredIngredients))
            {
                _currentScore += deliveredDish.BaseScore;
                OnScoreChanged?.Invoke(_currentScore);
                //TODO: xử lý effect khi người chơi giao đúng món ăn
            }
            else
            {
                // TODO: xử lý effect khi người chơi giao sai món ăn 
            }
        }
    }
}

