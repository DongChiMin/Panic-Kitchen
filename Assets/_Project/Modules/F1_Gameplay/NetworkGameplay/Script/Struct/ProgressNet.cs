using PanicKitchen.Item;
using Unity.Collections;
using Unity.Netcode;


namespace PanicKitchen.Network.Gameplay
{   
    [System.Serializable]
    public struct ProgressNet : INetworkSerializable, System.IEquatable<ProgressNet>
    {
        public bool IsStarted;
        public double StartTime;
        public double TotalTime;
        public float Progress;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer)
            where T : IReaderWriter
        {
            serializer.SerializeValue(ref IsStarted);
            serializer.SerializeValue(ref StartTime);
            serializer.SerializeValue(ref TotalTime);
            serializer.SerializeValue(ref Progress);
        }

        public bool Equals(ProgressNet other)
            {
                return IsStarted == other.IsStarted && StartTime == other.StartTime && TotalTime == other.TotalTime && Progress == other.Progress;
        }
    }
}