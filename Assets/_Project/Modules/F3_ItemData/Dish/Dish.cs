using System.Collections.Generic;
using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Item
{
    public class Dish : MonoBehaviour
    {
        [System.Serializable]
        public struct DishVisual
        {
            public IngredientRequirement ingredientRequirement;
            public GameObject visual;
        }

        public List<DishVisual> DishVisuals => _dishVisuals;

        [SerializeField] List<DishVisual> _dishVisuals = new List<DishVisual>();

        public void Init()
        {
            foreach(var visual in _dishVisuals)
            {
                if(visual.visual != null)
                {
                    visual.visual.SetActive(false);
                }
            }
        }

        public void RefreshVisual(List<IngredientRequirement> currentIngredients)
        {
            foreach (var dishVisual in _dishVisuals)
            {
                bool shouldBeActive = currentIngredients.Exists(req => req.ingredient == dishVisual.ingredientRequirement.ingredient && req.requiredState == dishVisual.ingredientRequirement.requiredState);
                dishVisual.visual.SetActive(shouldBeActive);
            }
        }
    }
}