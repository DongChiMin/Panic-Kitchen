using System;
using UnityEngine;

namespace PanicKitchen.Menu.Presentation
{
    public class FriendTabView : MonoBehaviour
    {
        public virtual void Show()
        {
            gameObject.SetActive(true);
        }

        public virtual void Hide(Action onComplete = null)
        {
            gameObject.SetActive(false);
            onComplete?.Invoke();
        }
    }
}
