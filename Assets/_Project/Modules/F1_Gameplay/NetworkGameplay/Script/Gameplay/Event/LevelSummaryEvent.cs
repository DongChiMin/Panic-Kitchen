using DongChiMin.Shared;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Payload tổng kết cuối level: host tính xong broadcast xuống mọi client
    /// để hai máy chạy hiệu ứng panel giống hệt nhau.
    /// </summary>
    [System.Serializable]
    public struct LevelSummaryResult : INetworkSerializable
    {
        public int DeliveredCount;
        public int DeliveredScore;   // tổng điểm từ các món giao đúng
        public int MissedCount;      // chỉ đơn bị hết thời gian
        public int MissedScore;      // điểm bị trừ vì đơn hết thời gian (<= 0)
        public int WrongCount;       // số lần giao sai món
        public int WrongScore;       // điểm bị trừ vì giao sai món (<= 0)
        public int Tips;
        public int Total;
        public int StarCount;        // 0-3, tính từ Total so với ngưỡng sao trong LevelSO

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref DeliveredCount);
            serializer.SerializeValue(ref DeliveredScore);
            serializer.SerializeValue(ref MissedCount);
            serializer.SerializeValue(ref MissedScore);
            serializer.SerializeValue(ref WrongCount);
            serializer.SerializeValue(ref WrongScore);
            serializer.SerializeValue(ref Tips);
            serializer.SerializeValue(ref Total);
            serializer.SerializeValue(ref StarCount);
        }
    }

    [CreateAssetMenu(fileName = "LevelSummaryEvent", menuName = "Events/UI/LevelSummaryEvent")]
    public class LevelSummaryEvent : GameEvent<LevelSummaryResult>
    {
    }
}
