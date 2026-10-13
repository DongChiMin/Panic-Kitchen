using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Holdable
{
    public class Pot : MonoBehaviour, IHighlightable
    {
        public Rigidbody Rigidbody => _rigidbody;
        public Collider Collider => _collider;

        [Header("Physics")]
        [SerializeField] private Rigidbody _rigidbody;
        [SerializeField] private Collider _collider;

        [Header("Highlight")]
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Color _highlightColor = Color.yellow;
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
