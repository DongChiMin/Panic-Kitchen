using UnityEngine;

namespace PanicKitchen.Core
{
    public interface ICarrier
    {
        ulong NetworkId { get; }  //ID của client đang cầm vật phẩm
        bool IsCarrying { get; }  //Kiểm tra xem Carrier có đang cầm vật phẩm hay không
        Transform GetHoldPoint();   //Lấy transform của điểm giữ đồ trên Carrier
        Transform Transform { get; } //Lấy transform của Carrier
    }
}
