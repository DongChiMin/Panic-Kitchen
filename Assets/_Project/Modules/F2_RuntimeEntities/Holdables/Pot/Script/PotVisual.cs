using System.Collections.Generic;
using PanicKitchen.Holdable;
using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Holdable
{
    public class PotVisual : MonoBehaviour
    {
        [SerializeField] private IngredientCarrierUI _plateIngredientUI;

        // Object gốc của súp trong asset pack, bật/tắt theo việc nồi có nguyên liệu hay không.
        [SerializeField] private GameObject _liquidRoot;

        // Các renderer của súp (mặt súp, bong bóng) được nhuộm theo màu nguyên liệu.
        [SerializeField] private Renderer[] _liquidRenderers;

        [Header("Màu theo nhiệt")]
        [Tooltip("Màu than khi món cháy hẳn.")]
        [SerializeField] private Color _burntColor = new Color(0.13f, 0.11f, 0.1f);
        [Tooltip("Trong lúc cảnh báo, món sẫm dần về màu cháy tối đa bao nhiêu (0..1).")]
        [SerializeField, Range(0f, 1f)] private float _maxScorchDuringWarning = 0.55f;
        [Tooltip("Tốc độ màu đuổi theo màu đích (càng lớn càng nhanh).")]
        [SerializeField, Min(0.1f)] private float _colorLerpSpeed = 6f;

        [Header("Hơi nước khi đun")]
        [Tooltip("Particle hơi nước bốc lên (con của nồi). Chỉ phát khi đang nấu trên bếp.")]
        [SerializeField] private ParticleSystem _steam;
        [Tooltip("Số hạt/giây lúc mới đun và lúc sôi hẳn (đã chín).")]
        [SerializeField] private Vector2 _steamRate = new Vector2(2f, 6f);
        [SerializeField] private Color _steamColor = new Color(1f, 1f, 1f, 0.45f);
        [Tooltip("Màu khói khi sắp cháy (đổi dần trong lúc cảnh báo).")]
        [SerializeField] private Color _scorchSmokeColor = new Color(0.25f, 0.23f, 0.22f, 0.6f);

        private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _propBlock;

        private readonly List<IngredientRequirement> _ingredients = new List<IngredientRequirement>();
        private float _cookAmount;   // 0..1 tiến độ nấu
        private float _burnAmount;   // 0..1 tiến độ cảnh báo cháy
        private Color _currentColor;
        private Color _targetColor;
        private bool _hasColor;

        public void Init(LevelSO levelData)
        {
            _plateIngredientUI.gameObject.SetActive(true);
            _plateIngredientUI.Init(levelData);
        }

        void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            _liquidRoot.SetActive(false);
            if (_steam != null) _steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        /// <summary>Bật/tắt hơi nước. Tắt thì chỉ ngừng phun, hạt cũ bay hết tự nhiên.</summary>
        public void SetCooking(bool isCooking)
        {
            if (_steam == null) return;

            if (isCooking)
            {
                UpdateSteam();
                if (!_steam.isPlaying) _steam.Play(true);
            }
            else
            {
                _steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void UpdateSteam()
        {
            if (_steam == null) return;

            var emission = _steam.emission;
            float rate = Mathf.Lerp(_steamRate.x, _steamRate.y, _cookAmount) * (1f + _burnAmount);
            emission.rateOverTime = rate;

            var main = _steam.main;
            main.startColor = Color.Lerp(_steamColor, _scorchSmokeColor, _burnAmount);
        }

        void Update()
        {
            if (!_hasColor || _currentColor == _targetColor) return;

            _currentColor = Color.Lerp(_currentColor, _targetColor, 1f - Mathf.Exp(-_colorLerpSpeed * Time.deltaTime));
            TintLiquid(_currentColor);
        }

        public void UpdateDishVisualLocally(DishSO showingRecipe, List<IngredientRequirement> localList)
        {
            _ingredients.Clear();
            _ingredients.AddRange(localList);

            // Nếu không có nguyên liệu nào, xóa visual hiện tại
            if (localList.Count == 0)
            {
                _plateIngredientUI.UpdateIngredientUI(showingRecipe, localList);
                _liquidRoot.SetActive(false);
                _hasColor = false;
                return;
            }

            //Hiển thị liquid và set màu dựa theo màu các nguyên liệu
            bool justAppeared = !_liquidRoot.activeSelf || !_hasColor;
            _liquidRoot.SetActive(true);
            RefreshTargetColor(snap: justAppeared);

            // Cập nhật UI hiển thị nguyên liệu trong nồi
            _plateIngredientUI.UpdateIngredientUI(showingRecipe, localList);
        }

        /// <summary>Gọi mỗi frame khi đang nấu: cook 0..1 (sống → chín), burn 0..1 (chín → sắp cháy).</summary>
        public void SetHeat(float cook, float burn)
        {
            if (Mathf.Approximately(cook, _cookAmount) && Mathf.Approximately(burn, _burnAmount)) return;

            _cookAmount = cook;
            _burnAmount = burn;
            UpdateSteam();
            if (_ingredients.Count > 0) RefreshTargetColor(snap: false);
        }

        private void RefreshTargetColor(bool snap)
        {
            _targetColor = GetAverageColor(_ingredients);
            if (snap || !_hasColor)
            {
                _currentColor = _targetColor;
                _hasColor = true;
                TintLiquid(_currentColor);
            }
        }

        private void TintLiquid(Color color)
        {
            foreach (Renderer renderer in _liquidRenderers)
            {
                if (renderer == null) continue;

                renderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(BaseColorID, color);
                renderer.SetPropertyBlock(_propBlock);
            }
        }

        private Color GetAverageColor(List<IngredientRequirement> ingredients)
        {
            Color mixedColor = GetStateColor(ingredients[0]);

            for (int i = 1; i < ingredients.Count; i++)
            {
                mixedColor = Color.Lerp(mixedColor, GetStateColor(ingredients[i]), 0.5f);
            }

            return mixedColor;
        }

        // Sống → chín đổi dần theo tiến độ nấu (không còn nhuộm nâu cứng); khi cảnh báo thì sẫm dần; cháy = màu than.
        private Color GetStateColor(IngredientRequirement requirement)
        {
            IngredientSO ingredient = requirement.ingredient;
            if (requirement.requiredState == PreparationState.Burnt) return _burntColor;

            Color raw = ingredient.Color;
            raw.a = 1f;
            Color cooked = ingredient.GetCookedColor();

            Color color = requirement.requiredState == PreparationState.Cooked
                ? cooked
                : Color.Lerp(raw, cooked, Mathf.SmoothStep(0f, 1f, _cookAmount));

            return Color.Lerp(color, _burntColor, _burnAmount * _maxScorchDuringWarning);
        }
    }
}
