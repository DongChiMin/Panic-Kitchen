using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Stations
{
    public class IngredientCrate : MonoBehaviour, IHighlightable
    {
        [Header("Highlight")]
        [SerializeField] private Renderer _renderer;
        private MaterialPropertyBlock _propBlock;
        private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
        }

        #region IHighlightable implementation
        public void OnHighlight()
        {
            _renderer.GetPropertyBlock(_propBlock);

            Color emissionColor = Color.yellow * 2f;
            _propBlock.SetColor(EmissionColorID, emissionColor);

            _renderer.SetPropertyBlock(_propBlock);
        }

        public void OnUnhighlight()
        {
            _renderer.GetPropertyBlock(_propBlock);

            Color emissionColor = Color.black;
            _propBlock.SetColor(EmissionColorID, emissionColor);

            _renderer.SetPropertyBlock(_propBlock);
        }
        #endregion
    }
}
