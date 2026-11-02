using System;
using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Holdable
{
    [RequireComponent(typeof(HighlightEmission))]
    public class IngredientItem : MonoBehaviour, IHighlightable
    {
        public Rigidbody Rigidbody => _rigidbody;
        public Collider Collider => _collider;

        [Header("Holdable Settings")]
        [SerializeField] private Rigidbody _rigidbody;
        [SerializeField] private Collider _collider;

        private HighlightEmission _highlight;

        void Awake()
        {
            _highlight = GetComponent<HighlightEmission>();
        }

        #region IHighlightable implementation
        public void OnHighlight() => _highlight.OnHighlight();
        public void OnUnhighlight() => _highlight.OnUnhighlight();
        #endregion
    }
}
