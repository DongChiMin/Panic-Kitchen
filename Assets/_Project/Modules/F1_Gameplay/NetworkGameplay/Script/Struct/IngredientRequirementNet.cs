using PanicKitchen.Item;
using Unity.Collections;
using Unity.Netcode;


namespace PanicKitchen.Network.Gameplay
{   
    [System.Serializable]
    public struct IngredientRequirementNet : INetworkSerializable, System.IEquatable<IngredientRequirementNet>
    {
        public FixedString32Bytes ingredientId; 
        public PreparationState requiredState;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ingredientId);
            serializer.SerializeValue(ref requiredState);
        }

        public bool Equals(IngredientRequirementNet other)
        {
            return ingredientId == other.ingredientId && requiredState == other.requiredState;
        }
    }
}