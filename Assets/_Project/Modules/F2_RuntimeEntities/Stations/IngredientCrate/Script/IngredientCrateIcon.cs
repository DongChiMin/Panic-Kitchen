using UnityEngine;

namespace PanicKitchen.Stations
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class IngredientCrateIcon : MonoBehaviour
    {
        [SerializeField] private IngredientCrate _crate;
        [SerializeField] private SpriteRenderer _iconRenderer;
        [SerializeField] private Sprite _iconOverride;

        [Header("Icon Layout")]
        [SerializeField] private Vector3 _localPosition = new Vector3(0f, 0.62f, 0f);
        [SerializeField] private Vector3 _localEulerAngles = new Vector3(90f, 0f, 0f);
        [SerializeField, Min(0.05f)] private float _worldSize = 0.72f;

        private void OnEnable() => Refresh();

#if UNITY_EDITOR
        private void OnValidate() => Refresh();
#endif

        public void Configure(IngredientCrate crate, SpriteRenderer iconRenderer, Sprite iconOverride = null)
        {
            _crate = crate;
            _iconRenderer = iconRenderer;
            _iconOverride = iconOverride;
            Refresh();
        }

        public void Refresh()
        {
            if (_crate == null || _iconRenderer == null) return;

            var ingredient = _crate.IngredientData;
            _iconRenderer.sprite = _iconOverride != null
                ? _iconOverride
                : ingredient != null ? ingredient.Icon : null;
            _iconRenderer.color = Color.white;
            _iconRenderer.enabled = _iconRenderer.sprite != null;

            Transform iconTransform = _iconRenderer.transform;
            iconTransform.localPosition = _localPosition;
            iconTransform.localRotation = Quaternion.Euler(_localEulerAngles);

            if (_iconRenderer.sprite != null)
            {
                Vector2 spriteSize = _iconRenderer.sprite.bounds.size;
                float largestSide = Mathf.Max(spriteSize.x, spriteSize.y);
                float uniformScale = largestSide > 0.0001f ? _worldSize / largestSide : 1f;
                iconTransform.localScale = Vector3.one * uniformScale;
            }
        }
    }
}
