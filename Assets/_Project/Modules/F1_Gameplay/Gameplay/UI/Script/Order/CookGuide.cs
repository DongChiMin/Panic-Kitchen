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

            if(cookingToolSprite == null)
            {
                _cookingTool.gameObject.SetActive(false);
                return;
            }
            else
            {
                _cookingTool.gameObject.SetActive(true);
                _cookingTool.sprite = cookingToolSprite;
            }
        }
    }
}
