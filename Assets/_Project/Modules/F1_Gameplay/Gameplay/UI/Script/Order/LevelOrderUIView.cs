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

        public void RemoveOrderItem(OrderItem orderItem)
        {
            Destroy(orderItem.gameObject);
        }
    }
}
