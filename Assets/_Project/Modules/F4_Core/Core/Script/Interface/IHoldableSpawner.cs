using UnityEngine;

namespace PanicKitchen.Core
{
    public interface IHoldableSpawner
    {
        IHoldable SpawnItem(ScriptableObject itemData, Vector3 position, Quaternion rotation);
        void DespawnItem(IHoldable holdable);
    }
}
