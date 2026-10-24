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

        [Header("Lobby Display")]
        public Sprite thumbnail;
        public int oneStarScore = 100;
        public int twoStarScore = 100;
        public int threeStarScore = 100;
        public int unlockOrder = 1;

        [Header("Danh sách công thức ĐƯỢC PHÉP làm trong Level này")]
        public List<DishSO> availableRecipes;

        [Header("Order Spawn Settings")]
        [SerializeField] public int MaxConcurrentOrders = 3;
    }
}
