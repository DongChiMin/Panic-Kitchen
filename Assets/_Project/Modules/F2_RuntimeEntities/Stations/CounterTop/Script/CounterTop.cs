using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Stations
{
    public class CounterTop : MonoBehaviour, IHighlightable
    {

        #region IHighlightable Implementation
        [Header("Highlight")]
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Color _highlightColor = Color.yellow;
        private MaterialPropertyBlock _propBlock;
        private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
        }

        public void OnHighlight()
        {            
            _renderer.GetPropertyBlock(_propBlock);

            Color emissionColor = _highlightColor;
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
