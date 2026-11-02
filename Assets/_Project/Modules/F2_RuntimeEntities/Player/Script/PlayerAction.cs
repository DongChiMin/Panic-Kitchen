using System;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PanicKitchen.Player
{
    [RequireComponent(typeof(HighlightEmission))]
    public partial class PlayerAction : MonoBehaviour, IHighlightable
    {
        private HighlightEmission _highlight;

        #region IHighlightable Implementation
        private void Awake()
        {
            _highlight = GetComponent<HighlightEmission>();
        }

        public void OnHighlight() => _highlight.OnHighlight();
        public void OnUnhighlight() => _highlight.OnUnhighlight();
        #endregion
    }
}
