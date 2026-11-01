using UnityEngine;

namespace PanicKitchen.Core
{
    public interface IInteractable
    {
        bool CanInteract(ulong clientId);   //Kiểm tra xem vật phẩm có thể được tương tác bởi ICarrier này hay không

        bool IsInteracting { get; } //Kiểm tra xem vật phẩm có đang được tương tác hay không
        PlayerInteractionType InteractionType { get; } //Hành động animation của người chơi khi tương tác
        // Xử lý nút Interact (Phím E - Thái rau, Bấm máy)
        void Server_StartInteract(); 
        void Server_StopInteract();
        Transform GetTransform(); //Lấy Transform của vật phẩm
    }
}
