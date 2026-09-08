using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Holdable
{
    public class IngredientPool : SceneObjectPooling<IngredientItem>
    {
        [SerializeField] private bool dontDestroyOnLoad = false;
        public static IngredientPool Instance { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (dontDestroyOnLoad)
            {
                DontDestroyOnLoad(gameObject);
                transform.SetParent(null);
            }
        }

    }
}
