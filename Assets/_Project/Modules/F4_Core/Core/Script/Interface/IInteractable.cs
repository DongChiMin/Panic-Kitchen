using UnityEngine;

namespace PanicKitchen.Core
{
    public interface IInteractable
    {
        bool CanInteract(ulong clientId);   //Kiểm tra xem vật phẩm có thể được tương tác bởi ICarrier này hay không

        // Xử lý nút Interact (Phím E - Thái rau, Bấm máy)
        void Server_Interact(ulong clientId); 

        // Xử lý nút PickDrop (Phím Space - Nhặt / Đặt đồ)
        void Server_PickDrop(ICarrier playerCarrier);

    }
}
