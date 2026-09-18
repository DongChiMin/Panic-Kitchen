using PanicKitchen.Core;
using PanicKitchen.Item;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class IngredientCrateNetworkAdapter : NetworkBehaviour
    {
        [SerializeField] private IngredientCrate _ingredientCrate;
        [SerializeField] private int _initialPoolSize = 10;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            _ingredientCrate.SetNetworkId(NetworkObjectId);

            _ingredientCrate.ItemRequested += OnItemRequested;
            
            RegisterPrefabToPool();
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _ingredientCrate.ItemRequested -= OnItemRequested;
        }

        private void OnItemRequested(IngredientCrate crate)
        {
            GameObject obj = NetworkItemSpawner.Instance.Server_SpawnItem(_ingredientCrate.IngredientData.rawPrefab, crate.GetHoldPoint().position, crate.GetHoldPoint().rotation);
            _ingredientCrate.Server_CarryItem(obj.GetComponent<IHoldable>());
        }

        private void RegisterPrefabToPool()
        {
            IngredientSO data = _ingredientCrate.IngredientData;
            NetworkItemSpawner.Instance.RegisterPrefab(data.GetPrefabForState(PreparationState.Raw), _initialPoolSize);

            if(data.canBeChopped && data.GetPrefabForState(PreparationState.Chopped) != null)
            {
                NetworkItemSpawner.Instance.RegisterPrefab(data.GetPrefabForState(PreparationState.Chopped), _initialPoolSize);
            }

            if(data.canBeCooked && data.GetPrefabForState(PreparationState.Cooked) != null)
            {
                NetworkItemSpawner.Instance.RegisterPrefab(data.GetPrefabForState(PreparationState.Cooked), _initialPoolSize);
            }
        }
    }
}