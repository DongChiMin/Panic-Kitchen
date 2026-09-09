using PanicKitchen.Core;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class IngredientCrateNetworkAdapter : NetworkBehaviour
    {
        [SerializeField] private NetworkObjectPool _ingredientPool;
        [SerializeField] private IngredientCrate _ingredientCrate;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _ingredientCrate.ItemRequested += OnItemRequested;
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _ingredientCrate.ItemRequested -= OnItemRequested;
        }

        private void OnItemRequested(IngredientCrate crate)
        {
            NetworkObject netObj = _ingredientPool.Instantiate(0, crate.GetHoldPoint().position, crate.GetHoldPoint().rotation);
            netObj.Spawn();
            _ingredientCrate.CarryItem(netObj.GetComponent<IHoldable>());
        }
    }
}