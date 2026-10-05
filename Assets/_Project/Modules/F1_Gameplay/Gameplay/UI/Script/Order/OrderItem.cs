using PanicKitchen.Item;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    public class OrderItem : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private IngredientCookGuideDatabaseSO _ingredientCookGuideDatabase;

        [Header("UI References")]
        [SerializeField] private Image _dishImage;
        
        public void Setup(Sprite dishSprite, float orderTimeLimit)
        {
        }
    }
}
