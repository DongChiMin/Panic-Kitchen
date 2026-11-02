using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Stations
{
    [RequireComponent(typeof(HighlightEmission))]
    public class SinkPlateDropper : MonoBehaviour, IHighlightable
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
