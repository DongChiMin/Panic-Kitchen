using System;
using UnityEngine;

namespace PanicKitchen.Core
{
    public interface IHoldable
    {
        // int NetworkObjectId { get; }    //Định danh duy nhất cho đối tượng mạng
        // ICarrier CurrentCarrier { get; }    //Đối tượng ICarrier hiện tại đang giữ vật phẩm này, nếu không có thì là null
        bool IsPickedUp { get; }  //Chỉ được nhặt nếu IsPickedUp = false

        bool CanBePickedUp(ulong clientId);   //Kiểm tra xem vật phẩm có thể được nhặt bởi ICarrier này hay không
        void Server_OnPickedUp(ICarrier newCarrier);   //Item đổi hành vi khi được nhặt (VD: tắt physics)
        void Server_OnDropped();   //Item đổi hành vi khi bị thả (VD: bật physics)
        Transform GetTransform();
        void ClearParent();

        Action<IHoldable> OnDespawn { get; set; }  //Sự kiện được gọi khi vật phẩm bị hủy (despawn) khỏi mạng

    }
}
