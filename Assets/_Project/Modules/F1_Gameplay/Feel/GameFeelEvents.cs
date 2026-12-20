using System;
using UnityEngine;

namespace PanicKitchen.Feel
{
    /// <summary>Các khoảnh khắc gameplay có thể gắn âm thanh / hiệu ứng.</summary>
    public enum FeelEvent
    {
        ChopStart, ChopStop,
        WashStart, WashStop, PlateWashed,
        CookStart, CookStop, CookDone,
        FireOn, FireOff,
        PickUp, PutDown,
        TimerTick, CountdownTick, LevelGo, StarEarned,
        OrderSpawned, OrderDelivered, OrderWrong, OrderExpired,
        // Thêm mới luôn đặt CUỐI enum: GameFeelConfig.asset lưu enum dạng số
        CookWarning, CookWarningStop, CookBurnt,
        /// <summary>Còn ≤ 20s (bắn một lần) — môi trường chuyển sang ánh vàng.</summary>
        LevelEnding,
        /// <summary>Hết giờ — NPC trang trí ăn mừng.</summary>
        TimeUp,
        /// <summary>Vứt đồ vào thùng rác (phát ở mọi máy).</summary>
        TrashItem,
        /// <summary>Người chơi xuất hiện trong màn.</summary>
        PlayerSpawn,
        /// <summary>Người chơi bắt đầu lướt (mọi máy nghe).</summary>
        Dash,
        /// <summary>Tổng kết: đạt ≥ 1 sao.</summary>
        LevelPassed,
        /// <summary>Dao chạm thớt — bắn đúng khung hình trong animation Chop (mọi máy).</summary>
        ChopHit,
        /// <summary>Tay chạm nước/đĩa — bắn mỗi vòng animation Wash (mọi máy).</summary>
        WashSplash,
        /// <summary>Trút món từ nồi/chảo ra đĩa (phát ở mọi máy).</summary>
        PotPour,
        /// <summary>Một nhịp đập của icon cảnh báo sắp cháy (đúng đỉnh phình to) — nhịp tăng dần theo mức nguy hiểm.</summary>
        CookWarningBeat,
        /// <summary>Đồ rời tay khi ném (phát ở mọi máy, đúng lúc thả chứ không phải lúc bắt đầu anim).</summary>
        Throw
    }

    /// <summary>
    /// Cầu nối một chiều logic → presentation: logic chỉ gọi <see cref="Raise"/> (1 dòng) tại điểm đã có sẵn,
    /// không biết gì về âm thanh/VFX. Ai lắng nghe (GameFeelDirector) quyết định phản ứng. Không có listener = không làm gì.
    /// Assembly này không phụ thuộc assembly nào nên cả logic lẫn UI đều tham chiếu được.
    /// </summary>
    public static class GameFeelEvents
    {
        /// <summary>(sự kiện, vị trí world, id nguồn để ghép Start/Stop của hiệu ứng lặp)</summary>
        public static event Action<FeelEvent, Vector3, int> Raised;

        /// <summary>Âm lượng SFX hiện tại (master × sfx). Bên có AudioManager gán vào; mặc định 1.</summary>
        public static Func<float> SfxVolumeProvider;

        /// <summary>Bật/tắt rung camera (Setting > Gameplay). Mặc định bật.</summary>
        public static Func<bool> ScreenShakeProvider;

        public static void Raise(FeelEvent feelEvent, Vector3 position, int sourceId = 0)
        {
            Raised?.Invoke(feelEvent, position, sourceId);
        }
    }
}
