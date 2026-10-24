using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    [CreateAssetMenu(fileName = "NewPlayerData", menuName = "PanicKitchen/PlayerData")]
    public class PlayerData : ScriptableObject
    {
        [Tooltip("Tên hiển thị của nhân vật")]
        public string CharacterName;

        [Tooltip("Model 3D của nhân vật")]
        public GameObject ModelPrefab;

        [Tooltip("Material của nhân vật")]
        public Material CharacterMaterial;
    }
}
