using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Máy này có thể sở hữu nhiều nhân vật (level <c>LevelSO.requiredPlayers</c> &gt; số người trong phòng, ví dụ chơi một
    /// mình level chia 2 khu). Chỉ một nhân vật nhận input tại một thời điểm; Tab đổi sang nhân vật kế tiếp.
    /// Thứ tự = thứ tự spawn (NetworkObjectId), nên nhân vật đầu tiên luôn là nhân vật chính.
    /// Chỉ chạy cục bộ; trạng thái "đang điều khiển" được đồng bộ qua <see cref="PlayerInputNetworkAdapter.IsControlled"/>.
    /// </summary>
    public static class LocalCharacterSwitcher
    {
        private static readonly List<PlayerInputNetworkAdapter> _owned = new List<PlayerInputNetworkAdapter>();
        private static PlayerInputNetworkAdapter _controlled;
        private static int _lastTickFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _owned.Clear();
            _controlled = null;
            _lastTickFrame = -1;
        }

        /// <summary>Nhân vật máy này đang điều khiển (null nếu chưa có nhân vật nào).</summary>
        public static PlayerInputNetworkAdapter Controlled => _controlled;

        /// <summary>Số nhân vật máy này sở hữu.</summary>
        public static int OwnedCount => _owned.Count;

        internal static void Register(PlayerInputNetworkAdapter player)
        {
            if (player == null || _owned.Contains(player)) return;
            _owned.Add(player);
            _owned.Sort((a, b) => a.NetworkObjectId.CompareTo(b.NetworkObjectId));
            if (_controlled == null) _controlled = _owned[0];
            Apply();
        }

        internal static void Unregister(PlayerInputNetworkAdapter player)
        {
            if (!_owned.Remove(player)) return;
            if (_controlled == player) _controlled = _owned.Count > 0 ? _owned[0] : null;
            Apply();
        }

        /// <summary>Mỗi nhân vật sở hữu gọi mỗi frame; chỉ lần gọi đầu tiên trong frame có tác dụng.</summary>
        internal static void Tick(bool switchPressed)
        {
            if (_lastTickFrame == Time.frameCount) return;
            _lastTickFrame = Time.frameCount;

            // Đang tạm dừng / intro (timeScale = 0) thì không đổi.
            if (switchPressed && _owned.Count > 1 && Time.timeScale > 0f) SelectNext();
        }

        public static void SelectNext()
        {
            if (_owned.Count < 2) return;
            int index = Mathf.Max(0, _owned.IndexOf(_controlled));
            _controlled = _owned[(index + 1) % _owned.Count];
            Apply();
        }

        private static void Apply()
        {
            foreach (PlayerInputNetworkAdapter player in _owned)
                if (player != null) player.SetControlledLocal(player == _controlled);
        }
    }
}
