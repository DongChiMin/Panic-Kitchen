using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Item
{
    [System.Serializable]
    public struct CookGuide
    {
        public PreparationState PreparationState;
        public Sprite icon;
    }

    [CreateAssetMenu(fileName = "New_Ingredient_Cook_Guide_Database", menuName = "PanicKitchen/Ingredient Cook Guide Database")]
    public class IngredientCookGuideDatabaseSO : ScriptableObject
    {
        public List<CookGuide> _cookGuides = new List<CookGuide>();
    }
}
