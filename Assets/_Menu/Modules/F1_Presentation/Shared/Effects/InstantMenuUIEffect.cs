using System;
using UnityEngine;
using DongChiMin.Shared;

namespace PanicKitchen.Menu.Presentation
{
    public sealed class InstantMenuUIEffect : BaseUIEffect
    {
        private void Reset()
        {
            _duration = 0f;
        }

        public override void Show(Action onComplete = null)
        {
            onComplete?.Invoke();
        }

        public override void Hide(Action onComplete = null)
        {
            onComplete?.Invoke();
        }
    }
}