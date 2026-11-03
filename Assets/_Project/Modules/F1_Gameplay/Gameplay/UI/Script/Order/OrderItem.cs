using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using PanicKitchen.Item;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    public class OrderItem : MonoBehaviour
    {
        public enum ExitKind
        {
            Delivered,
            Expired
        }

        [Header("Data")]
        [SerializeField] private IngredientCookGuideDatabaseSO _ingredientCookGuideDatabase;
        [SerializeField] private CookGuide _cookGuidePrefab;

        [Header("UI References")]
        [SerializeField] private Image _dishImage;
        [SerializeField] private RectTransform _cookGuideContainer;
        [SerializeField] private Slider _timerSlider; // Optional: hiển thị thời gian còn lại (1 → 0)

        [Header("Feedback")]
        [SerializeField] private Color _fillFull = new Color(0.45f, 0.85f, 0.3f);
        [SerializeField] private Color _fillMid = new Color(1f, 0.8f, 0.2f);
        [SerializeField] private Color _fillLow = new Color(0.95f, 0.25f, 0.2f);
        [Tooltip("Tỉ lệ thời gian còn lại để bắt đầu nhịp tim cảnh báo.")]
        [SerializeField, Range(0.05f, 0.5f)] private float _urgentRatio = 0.25f;

        private DishSO _dishSO;
        private float _timeLimit;
        private float _remainingTime;
        private Image _fillImage;
        private Tween _urgentTween;
        private bool _urgent;
        private bool _exiting;

        public DishSO Dish => _dishSO;

        private void Awake()
        {
            if (_timerSlider != null && _timerSlider.fillRect != null)
                _fillImage = _timerSlider.fillRect.GetComponent<Image>();
        }

        private void Update()
        {
            // Chỉ là hiển thị; việc hết hạn do server quyết định (OrderManager.OnOrderExpired)
            if (_timerSlider == null || _timeLimit <= 0f || _exiting) return;

            _remainingTime = Mathf.Max(0f, _remainingTime - Time.deltaTime);
            float ratio = _remainingTime / _timeLimit;
            _timerSlider.value = ratio;
            UpdateFeedback(ratio);
        }

        private void UpdateFeedback(float ratio)
        {
            if (_fillImage != null)
            {
                _fillImage.color = ratio > 0.5f
                    ? Color.Lerp(_fillMid, _fillFull, (ratio - 0.5f) * 2f)
                    : Color.Lerp(_fillLow, _fillMid, ratio * 2f);
            }

            bool urgent = ratio <= _urgentRatio;
            if (urgent == _urgent) return;
            _urgent = urgent;

            _urgentTween?.Kill();
            _urgentTween = null;
            if (urgent)
            {
                _urgentTween = transform
                    .DOScale(1.06f, 0.3f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetUpdate(true)
                    .SetLink(gameObject);
            }
            else
            {
                transform.localScale = Vector3.one;
            }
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

            PlayEnter();
        }

        public bool IsMatchingDish(DishSO dishSO)
        {
            return _dishSO == dishSO;
        }

        private void PlayEnter()
        {
            transform.localScale = Vector3.zero;
            transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Phát hiệu ứng rời đi rồi tự hủy. Đơn giao đúng: phóng to + biến mất; hết hạn: rung + đỏ + thu nhỏ.</summary>
        public void PlayExit(ExitKind kind)
        {
            if (_exiting) return;
            _exiting = true;

            _urgentTween?.Kill();
            transform.DOKill();

            Sequence seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (kind == ExitKind.Delivered)
            {
                seq.Append(transform.DOScale(1.2f, 0.12f).SetEase(Ease.OutQuad));
                seq.Append(transform.DOScale(0f, 0.25f).SetEase(Ease.InBack));
            }
            else
            {
                if (_fillImage != null) _fillImage.color = _fillLow;
                seq.Append(((RectTransform)transform).DOShakeAnchorPos(0.3f, new Vector2(14f, 0f), 30, 0f, false, true));
                seq.Append(transform.DOScale(0f, 0.2f).SetEase(Ease.InBack));
            }
            seq.OnComplete(() => Destroy(gameObject));
        }

        private void OnDestroy()
        {
            _urgentTween?.Kill();
        }
    }
}
