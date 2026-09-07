using UnityEngine;

namespace PanicKitchen.Core
{
    public interface IHighlightable
    {
        void OnHighlight();   //Khi đối tượng được highlight (VD: đổi màu, bật outline)
        void OnUnhighlight();   //Khi đối tượng bị unhighlight (VD: trả về màu cũ, tắt outline)
    }
}
