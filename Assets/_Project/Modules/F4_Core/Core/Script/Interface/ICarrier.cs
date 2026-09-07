using UnityEngine;

namespace PanicKitchen.Core
{
    public interface ICarrier
    {
        Transform GetHoldPoint();   //Lấy transform của điểm giữ đồ trên Carrier
    }
}
