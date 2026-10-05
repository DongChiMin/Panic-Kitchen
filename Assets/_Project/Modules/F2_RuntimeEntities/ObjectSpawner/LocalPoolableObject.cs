using UnityEngine;
using System;

namespace PanicKitchen.LocalObjectSpawner
{
    public class LocalPoolableObject : MonoBehaviour
    {
        private LocalObjectPool _ownerPool;

        public void SetOwnerPool(LocalObjectPool pool)
        {
            _ownerPool = pool;
        }

        public void DespawnSelf()
        {
            if (_ownerPool != null)
            {
                _ownerPool.ReturnToPool(this);
            }
            else
            {
                Debug.LogWarning($"No owner pool assigned for {gameObject.name}. Destroying the object instead.");
                Destroy(gameObject);
            }
        }
    }
}