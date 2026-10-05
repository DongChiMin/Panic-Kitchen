using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    public class LevelOrderController : MonoBehaviour
    {
        void OnEnable()
        {
            OrderController.Instance.OnOrderSpawned += HandleOrderSpawned;
            OrderController.Instance.OnOrderDespawned += HandleOrderDespawned;
        }

        void OnDisable()
        {
            OrderController.Instance.OnOrderSpawned -= HandleOrderSpawned;
            OrderController.Instance.OnOrderDespawned -= HandleOrderDespawned;
        }

        private void HandleOrderSpawned(DishSO newOrder)
        {
            
        }

        private void HandleOrderDespawned(DishSO despawnedOrder)
        {
            
        }
    }
}
