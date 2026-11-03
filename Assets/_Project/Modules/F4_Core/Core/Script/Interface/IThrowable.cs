using UnityEngine;

namespace PanicKitchen.Core
{
    public interface IThrowable
    {
        bool CanThrow { get; }   //Chỉ Ingredient được ném, Plate/Pot thì không

        void Server_OnThrown(Vector3 velocity);   //Item đã bị tách khỏi carrier; bật physics và phóng đi với vận tốc ban đầu
    }
}
