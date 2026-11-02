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

        // Trạng thái đang chặt chỉ đổi ở server, đồng bộ để mọi client ẩn/hiện dao trên thớt
        private NetworkVariable<bool> _isChopping = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _choppingBoard.OnChopCompleted += OnChopCompleted;
            _choppingBoard.OnInteractingChanged += HandleInteractingChanged;
            _isChopping.OnValueChanged += HandleIsChoppingChanged;
            _choppingBoard.SetNetworkId(NetworkObjectId);
            _choppingBoard.SetKnifeVisible(!_isChopping.Value);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _choppingBoard.OnChopCompleted -= OnChopCompleted;
            _choppingBoard.OnInteractingChanged -= HandleInteractingChanged;
            _isChopping.OnValueChanged -= HandleIsChoppingChanged;
        }

        private void HandleInteractingChanged(bool isInteracting)
        {
            if (IsServer) _isChopping.Value = isInteracting;
        }

        private void HandleIsChoppingChanged(bool previousValue, bool newValue)
        {
            _choppingBoard.SetKnifeVisible(!newValue);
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