using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    public class LevelOrderUIController : MonoBehaviour
    {
        [SerializeField] private LevelOrderUIView _view;
        private List<OrderItem> _activeOrderItems = new List<OrderItem>();

        void OnEnable()
        {
            OrderManager.Instance.OnOrderSpawned += HandleOrderSpawned;
            OrderManager.Instance.OnCorrectOrderDelivered += HandleOrderDespawned;
            OrderManager.Instance.OnWrongOrderDelivered += HandleWrongOrderDelivered;
        }

        void OnDisable()
        {
            OrderManager.Instance.OnOrderSpawned -= HandleOrderSpawned;
            OrderManager.Instance.OnCorrectOrderDelivered -= HandleOrderDespawned;
            OrderManager.Instance.OnWrongOrderDelivered -= HandleWrongOrderDelivered;
        }

        private void HandleOrderSpawned(DishSO newOrder)
        {
            OrderItem orderItem = _view.AddOrderItem(newOrder);
            _activeOrderItems.Add(orderItem);
        }

        private void HandleOrderDespawned(DishSO despawnedOrder)
        {
            bool orderFound = false;
            if (_activeOrderItems.Count > 0)
            {
                //Duyệt queue để tìm OrderItem đầu tiên khớp
                foreach (var orderItem in _activeOrderItems)
                {
                    if (orderItem.IsMatchingDish(despawnedOrder))
                    {
                        orderFound = true;
                        _view.RemoveOrderItem(orderItem);
                        _activeOrderItems.Remove(orderItem); // Loại bỏ OrderItem khỏi list
                        break;
                    }
                }
            }

            if (!orderFound)
            {
                Debug.LogWarning("Không tìm thấy OrderUIItem khớp với món ăn đã giao: " + despawnedOrder.name);
            }
        }

        private void HandleWrongOrderDelivered()
        {
            //TODO: xử lý effect khi người chơi giao sai món ăn
            Debug.Log("Người chơi giao sai món ăn");
        }
    }
}
