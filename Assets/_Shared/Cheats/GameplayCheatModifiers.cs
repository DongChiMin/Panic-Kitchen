using UnityEngine;

namespace DongChiMin.Shared.Cheats
{
    /// <summary>
    /// Hệ số cheat đọc bởi code gameplay (PlayerMover, IngredientNetworkAdapter). Mặc định trung tính nên release build
    /// không bị ảnh hưởng; chỉ cheat panel (Editor/Development Build) mới đổi giá trị, qua <c>CheatController</c> để đồng bộ mọi máy.
    /// </summary>
    public static class GameplayCheatModifiers
    {
        public static float MoveSpeedMultiplier = 1f;
        public static float ChopSpeedMultiplier = 1f;
        public static bool NoDashCooldown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            MoveSpeedMultiplier = 1f;
            ChopSpeedMultiplier = 1f;
            NoDashCooldown = false;
        }
    }
}
