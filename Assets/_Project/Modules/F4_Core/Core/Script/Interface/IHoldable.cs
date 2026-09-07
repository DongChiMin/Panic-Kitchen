using UnityEngine;

namespace PanicKitchen.Core
{
    public interface IHoldable
    {
        int NetworkObjectId { get; }    //Định danh duy nhất cho đối tượng mạng
        ICarrier CurrentCarrier { get; }    //Đối tượng ICarrier hiện tại đang giữ vật phẩm này, nếu không có thì là null
        bool IsPickedUp => CurrentCarrier != null;  //Chỉ được nhặt nếu IsPickedUp = false

        bool CanBePickedUp(ulong clientId);   //Kiểm tra xem vật phẩm có thể được nhặt bởi ICarrier này hay không
        void OnPickedUp(ICarrier newCarrier);   //Item đổi hành vi khi được nhặt (VD: tắt physics)
        void OnDropped();   //Item đổi hành vi khi bị thả (VD: bật physics)
        Transform GetTransform();
        void ClearParent();

    }
}
