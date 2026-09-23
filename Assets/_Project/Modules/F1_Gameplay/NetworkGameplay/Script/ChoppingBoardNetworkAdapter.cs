using PanicKitchen.Core;
using PanicKitchen.Item;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class ChoppingBoardNetworkAdapter : NetworkBehaviour
    {
        [SerializeField] private ChoppingBoard _choppingBoard;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _choppingBoard.OnChopCompleted += OnChopCompleted;
            _choppingBoard.SetNetworkId(NetworkObjectId);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _choppingBoard.OnChopCompleted -= OnChopCompleted;
        }

        private void OnChopCompleted(ChoppingBoard board)
        {
            //Lấy dữ liệu món ăn đang ở ChoppingBoard
            board.CarryingItem.GetTransform().TryGetComponent(out IngredientNetworkAdapter ingredient);
            if (ingredient == null)
            {
                Debug.LogError("ChoppingBoardNetworkAdapter: The item on the chopping board is not an IngredientNetworkAdapter.");
                return;
            }
            IngredientSO ingredientSO = ingredient.IngredientData;

            //Bỏ vật thể cũ ra khỏi ChoppingBoard
            IHoldable oldRawItem = board.CarryingItem;
            board.Server_DropItem();
            NetworkItemSpawner.Instance.Server_DespawnItem(oldRawItem.GetTransform().gameObject);

            //Spawn vật thể mới (đã được chế biến)
            GameObject choppedIngredientPrefab = ingredientSO.GetPrefabForState(PreparationState.Chopped);
            GameObject newChoppedItem = NetworkItemSpawner.Instance.Server_SpawnItem(choppedIngredientPrefab, board.GetHoldPoint().position, board.GetHoldPoint().rotation);
            
            //Gán vật thể vào ChoppingBoard
            if (newChoppedItem.TryGetComponent(out IHoldable newHoldable))
            {
                newHoldable.Server_OnPickedUp(_choppingBoard);
                board.Server_CarryItem(newHoldable);
            }
            else
            {
                Debug.LogError("ChoppingBoardNetworkAdapter: The spawned chopped item does not implement IHoldable.");
            }

        }
    }
}