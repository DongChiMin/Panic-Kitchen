using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    public class LevelOrderUIView : MonoBehaviour
    {
        [SerializeField] private OrderItem _orderItemPrefab;
        [SerializeField] private Transform _orderItemContainer;

        public OrderItem AddOrderItem(DishSO dishSO)
        {
            OrderItem orderItem = Instantiate(_orderItemPrefab, _orderItemContainer);
            orderItem.Setup(dishSO);
            return orderItem;
        }

        public void RemoveOrderItem(OrderItem orderItem, OrderItem.ExitKind kind)
        {
            orderItem.PlayExit(kind);
        }

        /// <summary>Rung cả dải đơn hàng (giao sai món).</summary>
        public void ShakeOrders()
        {
            HudFeedback.Shake(transform as RectTransform, 16f, 0.35f);
        }
    }
}
