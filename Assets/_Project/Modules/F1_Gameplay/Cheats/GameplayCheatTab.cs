#if UNITY_EDITOR || DEVELOPMENT_BUILD
using DongChiMin.Shared.Cheats;
using Mod = DongChiMin.Shared.Cheats.GameplayCheatModifiers;
using PanicKitchen.Gameplay.UI;
using UnityEngine;

namespace PanicKitchen.Cheats
{
    /// <summary>
    /// Tab "Gameplay": mọi cheat đi qua <see cref="CheatController"/> (NetworkBehaviour trong scene Gameplay) nên chỉ
    /// host mới dùng được, và hiệu ứng (thời gian, hệ số) được báo xuống từng máy. Thêm cheat mới: thêm một dòng AddButton/AddToggle.
    /// </summary>
    internal static class GameplayCheatTab
    {
        private static CheatController _controller;

        private static CheatController Controller
        {
            get
            {
                if (_controller == null) _controller = Object.FindFirstObjectByType<CheatController>();
                return _controller;
            }
        }

        private static bool Available => CheatController.IsAvailable && Controller != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            _controller = null;

            var tab = CheatRegistry.GetOrCreateTab("Gameplay", 10);
            tab.AddLabel(() => Available ? "Host đang chơi ván: cheat hoạt động." : "Chỉ dùng được khi là host trong scene Gameplay.");

            tab.AddButton("Điểm +100", () => Controller.AddScore(100), () => Available);
            tab.AddButton("Điểm +1000", () => Controller.AddScore(1000), () => Available);
            tab.AddButton("Điểm -100", () => Controller.AddScore(-100), () => Available);
            tab.AddButton("Thêm 1 order", () => Controller.SpawnOrder(), () => Available);
            tab.AddButton("Hoàn thành order cũ nhất (+điểm)", () => Controller.CompleteOldestOrder(), () => Available);
            tab.AddButton("Thời gian +30s", () => Controller.SkipTime(-30f), () => Available);
            tab.AddButton("Thời gian -30s", () => Controller.SkipTime(30f), () => Available);
            tab.AddButton("Kết thúc level ngay", () => Controller.EndLevel(), () => Available);

            tab.AddToggle("Chặt nhanh x5", () => Mod.ChopSpeedMultiplier > 1f, on => Apply(Mod.MoveSpeedMultiplier, on ? 5f : 1f, Mod.NoDashCooldown), () => Available);
            tab.AddToggle("Chạy nhanh x1.5", () => Mod.MoveSpeedMultiplier > 1f, on => Apply(on ? 1.5f : 1f, Mod.ChopSpeedMultiplier, Mod.NoDashCooldown), () => Available);
            tab.AddToggle("Bỏ cooldown dash", () => Mod.NoDashCooldown, on => Apply(Mod.MoveSpeedMultiplier, Mod.ChopSpeedMultiplier, on), () => Available);
        }

        private static void Apply(float move, float chop, bool noDash) => Controller.SetModifiers(move, chop, noDash);
    }
}
#endif
