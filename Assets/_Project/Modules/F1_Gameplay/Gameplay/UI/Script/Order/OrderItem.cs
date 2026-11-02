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
        [SerializeField] private Slider _timerSlider; // Optional: hiển thị thời gian còn lại (1 → 0)
        private DishSO _dishSO;
        private float _timeLimit;
        private float _remainingTime;

        private void Update()
        {
            // Chỉ là hiển thị; việc hết hạn do server quyết định (OrderManager.OnOrderExpired)
            if (_timerSlider == null || _timeLimit <= 0f) return;

            _remainingTime = Mathf.Max(0f, _remainingTime - Time.deltaTime);
            _timerSlider.value = _remainingTime / _timeLimit;
        }

        public void Setup(DishSO dishSO)
        {
            _dishSO = dishSO;
            _dishImage.sprite = dishSO.DishIcon;

            _timeLimit = dishSO.OrderTimeLimit;
            _remainingTime = _timeLimit;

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
