using UnityEngine;

namespace DongChiMin.Shared
{
    /// <summary>Màu nhận diện từng slot người chơi — dùng chung cho vòng chân nhân vật (lobby + gameplay) và viền PlayerFrame.</summary>
    public static class LobbySlotColors
    {
        private static readonly Color[] Colors =
        {
            new Color(0.20f, 0.45f, 1f),
            new Color(1f, 0.80f, 0.10f),
            new Color(0.95f, 0.25f, 0.20f),
            new Color(0.20f, 0.75f, 0.30f),
        };

        public static Color Get(int slotIndex) => Colors[Mathf.Abs(slotIndex) % Colors.Length];
    }
}
