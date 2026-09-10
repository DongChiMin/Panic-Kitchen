using PanicKitchen.Core;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class IngredientCrateNetworkAdapter : NetworkBehaviour
    {
        [SerializeField] private IngredientCrate _ingredientCrate;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _ingredientCrate.ItemRequested += OnItemRequested;
            NetworkItemSpawner.Instance.RegisterPrefab(_ingredientCrate.IngredientData.rawPrefab, 10);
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
    }
}