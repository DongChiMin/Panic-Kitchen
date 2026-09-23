using UnityEngine;

namespace PanicKitchen.Core
{
    public interface ICarrier
    {
        //CARRY
        ulong NetworkId { get; }  //ID của client đang cầm vật phẩm
        IHoldable CarryingItem { get; } //Lấy vật phẩm đang được cầm bởi Carrier
        bool CanCarry(IHoldable holdable);   //Kiểm tra xem Carrier có thể cầm vật phẩm bởi ICarrier này hay không
        void Server_CarryItem(IHoldable holdable); //Cầm vật phẩm

        //Transform
        Transform GetHoldPoint();   //Lấy transform của điểm giữ đồ trên Carrier
        Transform Transform { get; } //Lấy transform của Carrier
    }
}
