using UnityEngine;

namespace PanicKitchen.Core
{
    public interface IDropper
    {
        //GIVE/DROP
        bool CanDropItem {get;}
        IHoldable ItemToDrop {get; } //Lấy vật phẩm từ Carrier
        void Server_DropItem();

        //Transform
        Transform Transform { get; } //Lấy transform của Carrier
    }
}
