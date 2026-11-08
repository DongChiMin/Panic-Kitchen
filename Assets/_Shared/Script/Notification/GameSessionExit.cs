using System;
using System.Threading.Tasks;
using UnityEngine;

namespace DongChiMin.Shared
{
    /// <summary>
    /// Cổng "rời game đang chơi" dùng chung: gameplay (không tham chiếu được _Menu) gọi <see cref="Leave"/>,
    /// khu _Menu gán <see cref="Handler"/> để rời lobby, đóng Netcode và quay về menu.
    /// </summary>
    public static class GameSessionExit
    {
        public static Func<Task> Handler;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Handler = null;

        public static void Leave()
        {
            if (Handler == null) { Debug.LogWarning("[GameSessionExit] Chưa có handler rời game (thiếu khu _Menu?)."); return; }
            _ = Handler();
        }
    }
}
