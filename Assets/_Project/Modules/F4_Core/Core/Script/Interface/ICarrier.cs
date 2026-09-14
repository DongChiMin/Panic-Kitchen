using UnityEngine;

namespace PanicKitchen.Core
{
    public interface ICarrier
    {
        //CARRY
        ulong NetworkId { get; }  //ID của client đang cầm vật phẩm
        bool IsCarrying { get; }  //Kiểm tra xem Carrier có đang cầm vật phẩm hay không     
        IHoldable CarryingItem { get; } //Lấy vật phẩm đang được cầm bởi Carrier
        bool CanCarry(IHoldable holdable);   //Kiểm tra xem Carrier có thể cầm vật phẩm bởi ICarrier này hay không
        void Server_CarryItem(IHoldable holdable); //Cầm vật phẩm

        //GIVE/DROP
        bool CanGiveItem {get;}
        IHoldable ItemToGive {get; } //Lấy vật phẩm từ Carrier
        void Server_DropItem();

        //Transform
        Transform GetHoldPoint();   //Lấy transform của điểm giữ đồ trên Carrier
        Transform Transform { get; } //Lấy transform của Carrier

        //Các sự kiện
        bool IsBeingDisable { get;} //Nếu = true thì CarrierZone sẽ bỏ qua Carrier này
    }
}
