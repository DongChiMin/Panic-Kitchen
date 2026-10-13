using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Item;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    public class OrderItem : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private IngredientCookGuideDatabaseSO _ingredientCookGuideDatabase;
        [SerializeField] private CookGuide _cookGuidePrefab;

        [Header("UI References")]
        [SerializeField] private Image _dishImage;
        [SerializeField] private RectTransform _cookGuideContainer;
        private DishSO _dishSO;
        
        public void Setup(DishSO dishSO)
        {
            _dishSO = dishSO;
            _dishImage.sprite = dishSO.DishIcon;

            //TODO: time limit
            float timeLimit = dishSO.OrderTimeLimit;

            //Xóa các CookGuide cũ nếu có (TODO: về sau dùng Object Pooling)
            foreach (Transform child in _cookGuideContainer)
            {
                Destroy(child.gameObject);
            }

            foreach (var ingredientRequirement in dishSO.requiredIngredients)
            {
                CookGuide cookGuide = Instantiate(_cookGuidePrefab, _cookGuideContainer);
                Sprite ingredientSprite = ingredientRequirement.ingredient.Icon;
                Sprite cookingToolSprite = _ingredientCookGuideDatabase.GetCookingToolSprite(ingredientRequirement.requiredState);

                cookGuide.Setup(ingredientSprite, cookingToolSprite);
            }

            //Rebuild layout to ensure proper positioning of the instantiated CookGuide element
            LayoutRebuilder.ForceRebuildLayoutImmediate(_cookGuideContainer);
        }

        public bool IsMatchingDish(DishSO dishSO)
        {
            return _dishSO == dishSO;
        }
    }
}
