using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    public class LevelOrderUIController : MonoBehaviour
    {
        private static readonly Color CorrectColor = new Color(1f, 0.85f, 0.25f);
        private static readonly Color WrongColor = new Color(1f, 0.3f, 0.25f);

        [SerializeField] private LevelOrderUIView _view;
        private List<OrderItem> _activeOrderItems = new List<OrderItem>();

        void OnEnable()
        {
            OrderManager.Instance.OnOrderSpawned += HandleOrderSpawned;
            OrderManager.Instance.OnCorrectOrderDelivered += HandleCorrectOrderDelivered;
            OrderManager.Instance.OnWrongOrderDelivered += HandleWrongOrderDelivered;
            OrderManager.Instance.OnOrderExpired += HandleOrderExpired;
        }

        void OnDisable()
        {
            OrderManager.Instance.OnOrderSpawned -= HandleOrderSpawned;
            OrderManager.Instance.OnCorrectOrderDelivered -= HandleCorrectOrderDelivered;
            OrderManager.Instance.OnWrongOrderDelivered -= HandleWrongOrderDelivered;
            OrderManager.Instance.OnOrderExpired -= HandleOrderExpired;
        }

        private void HandleOrderExpired(DishSO expiredOrder)
        {
            // Server gỡ đơn cũ nhất khớp món, nên UI cũng gỡ OrderItem đầu tiên khớp
            OrderItem removed = RemoveFirstMatching(expiredOrder, OrderItem.ExitKind.Expired);
            if (removed == null) return;

            HudFeedback.Flash(new Color(0.9f, 0.1f, 0.1f, 0.18f), 0.4f);
            _view.ShakeOrders();
        }

        private void HandleCorrectOrderDelivered(DishSO deliveredOrder)
        {
            RectTransform from = FindFirstMatching(deliveredOrder)?.transform as RectTransform;
            RemoveFirstMatching(deliveredOrder, OrderItem.ExitKind.Delivered);

            HudFeedback.FloatingTextAtRect($"+{deliveredOrder.BaseScore}", CorrectColor, from, 72f);
            HudFeedback.Flash(new Color(1f, 0.95f, 0.5f, 0.12f), 0.3f);
        }

        private void HandleOrderSpawned(DishSO newOrder)
        {
            OrderItem orderItem = _view.AddOrderItem(newOrder);
            _activeOrderItems.Add(orderItem);
        }

        private OrderItem FindFirstMatching(DishSO dish)
        {
            foreach (var orderItem in _activeOrderItems)
            {
                if (orderItem != null && orderItem.IsMatchingDish(dish)) return orderItem;
            }
            return null;
        }

        private OrderItem RemoveFirstMatching(DishSO dish, OrderItem.ExitKind kind)
        {
            OrderItem match = FindFirstMatching(dish);
            if (match == null)
            {
                Debug.LogWarning("Không tìm thấy OrderUIItem khớp với món ăn đã giao: " + dish.name);
                return null;
            }

            _activeOrderItems.Remove(match);
            _view.RemoveOrderItem(match, kind);
            return match;
        }

        private void HandleWrongOrderDelivered()
        {
            _view.ShakeOrders();
            HudFeedback.Flash(new Color(0.9f, 0.1f, 0.1f, 0.22f), 0.4f);
            HudFeedback.FloatingText("Wrong order!", WrongColor, new Vector2(Screen.width * 0.5f, Screen.height * 0.62f), 80f);
        }
    }
}
