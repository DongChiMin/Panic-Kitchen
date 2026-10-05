using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    public class CookGuide : MonoBehaviour
    {
        [SerializeField] private Image _ingredient;
        [SerializeField] private Image _cookingTool;

        public void Setup(Sprite ingredientSprite, Sprite cookingToolSprite)
        {
            _ingredient.sprite = ingredientSprite;
            _cookingTool.sprite = cookingToolSprite;
        }
    }
}
