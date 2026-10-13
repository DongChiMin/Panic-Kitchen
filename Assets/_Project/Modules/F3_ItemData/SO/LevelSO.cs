using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Item
{
    [CreateAssetMenu(fileName = "New_Level", menuName = "PanicKitchen/Level")]
    public class LevelSO : ScriptableObject
    {
        public string levelName;
        public float levelDuration = 180f;
        public bool PlateBeDirty = false;

        [Header("Danh sách công thức ĐƯỢC PHÉP làm trong Level này")]
        public List<DishSO> availableRecipes;

        [Header("Order Spawn Settings")]
        [SerializeField] public int MaxConcurrentOrders = 3;
    }
}
