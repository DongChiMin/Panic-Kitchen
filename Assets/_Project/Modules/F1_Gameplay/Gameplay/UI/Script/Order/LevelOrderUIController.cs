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

        private OrderManager _subscribed;

        void OnEnable() => TrySubscribe();

        // OrderManager có thể chưa có Instance lúc OnEnable (thứ tự Awake không cố định) → thử lại ở Start.
        void Start() => TrySubscribe();

        void OnDisable()
        {
            if (_subscribed == null) return;
            _subscribed.OnOrderSpawned -= HandleOrderSpawned;
            _subscribed.OnCorrectOrderDelivered -= HandleCorrectOrderDelivered;
            _subscribed.OnWrongOrderDelivered -= HandleWrongOrderDelivered;
            _subscribed.OnOrderExpired -= HandleOrderExpired;
            _subscribed = null;
        }

        private void TrySubscribe()
        {
            if (_subscribed != null || OrderManager.Instance == null) return;
            _subscribed = OrderManager.Instance;
            _subscribed.OnOrderSpawned += HandleOrderSpawned;
            _subscribed.OnCorrectOrderDelivered += HandleCorrectOrderDelivered;
            _subscribed.OnWrongOrderDelivered += HandleWrongOrderDelivered;
            _subscribed.OnOrderExpired += HandleOrderExpired;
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
            RemoveFirstMatching(deliveredOrder, OrderItem.ExitKind.Delivered);

            HudFeedback.Flash(new Color(1f, 0.95f, 0.5f, 0.12f), 0.3f);

            // Đồng xu toé ra từ quầy giao (nếu thấy trên màn hình) bay về điểm số
            Camera cam = Camera.main;
            DeliveryCounterNetworkAdapter counter = DeliveryCounterNetworkAdapter.Instance;
            Vector3 origin = cam != null && counter != null
                ? cam.WorldToScreenPoint(counter.transform.position + Vector3.up * 1.2f)
                : Vector3.zero;
            if (origin.z > 0f && cam.pixelRect.Contains((Vector2)origin))
                HudFeedback.FlyCoins(origin, Mathf.Clamp(deliveredOrder.BaseScore / 20, 3, 8));
            else
                origin = new Vector2(Screen.width * 0.5f, Screen.height * 0.6f);

            HudFeedback.FloatingText($"+{deliveredOrder.BaseScore}", CorrectColor, origin, 72f);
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
