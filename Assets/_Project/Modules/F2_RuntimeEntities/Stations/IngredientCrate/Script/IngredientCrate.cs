using System;
using PanicKitchen.Core;
using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Stations
{
    [RequireComponent(typeof(HighlightEmission))]
    public class IngredientCrate : MonoBehaviour, IHighlightable
    {
        public IngredientSO IngredientData => _ingredientData;

        [Header("Data")]
        [SerializeField] private IngredientSO _ingredientData;

        private HighlightEmission _highlight;

        public void ConfigureIngredient(IngredientSO ingredientData)
        {
            _ingredientData = ingredientData;
        }

        void Awake()
        {
            _highlight = GetComponent<HighlightEmission>();
        }

        #region IHighlightable Implementation
        public void OnHighlight() => _highlight.OnHighlight();
        public void OnUnhighlight() => _highlight.OnUnhighlight();
        #endregion
    }
}
