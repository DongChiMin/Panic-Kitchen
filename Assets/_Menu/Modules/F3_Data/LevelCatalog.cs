using UnityEngine;

namespace PanicKitchen.Data
{
    [System.Serializable]
    public class LevelDefinition
    {
        public string title;
        public string sceneName = "Gameplay";
        public int oneStar = 100;
        public int twoStars = 200;
        public int threeStars = 300;
        public Vector2 mapPosition;
        public Vector3 spawnOrigin = new Vector3(0, 1, 0);

        public int StarsForScore(int score) => score >= threeStars ? 3 : score >= twoStars ? 2 : score >= oneStar ? 1 : 0;
    }

    [CreateAssetMenu(menuName = "PanicKitchen/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        public LevelDefinition[] levels;
        public GameObject gameplayPlayerPrefab;
        private static LevelCatalog _current;
        public static LevelCatalog Current => _current != null ? _current : (_current = Resources.Load<LevelCatalog>("LevelCatalog"));
    }
}
