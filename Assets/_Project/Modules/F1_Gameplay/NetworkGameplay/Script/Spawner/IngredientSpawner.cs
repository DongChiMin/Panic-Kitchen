// using PanicKitchen.Core;
// using PanicKitchen.Item;
// using Unity.Netcode;
// using UnityEngine;

// namespace PanicKitchen.Network.Gameplay
// {
//     public class IngredientSpawner : MonoBehaviour, IHoldableSpawner
//     {
//         public static IHoldableSpawner Instance { get; private set; }

//         void Awake()
//         {
//             if(Instance != null && Instance != GetComponent<IHoldableSpawner>())
//             {
//                 Destroy(gameObject);
//             }
//             else
//             {
//                 Instance = this;
//             }
//         }

//         public IHoldable SpawnItem(ScriptableObject itemData, Vector3 position, Quaternion rotation)
//         {
//             IngredientSO ingredientData = itemData as IngredientSO;
//             GameObject instance = Instantiate(ingredientData.rawPrefab, position, rotation);
//             NetworkObject netObj = instance.GetComponent<NetworkObject>();
//             netObj.Spawn();

//             return instance.GetComponent<IHoldable>();
//         }

//         public void DespawnItem(IHoldable holdable)
//         {
//             NetworkObject netObj = holdable.GetTransform().GetComponent<NetworkObject>();
//             netObj.Despawn(false);
//         }
//     }
// }