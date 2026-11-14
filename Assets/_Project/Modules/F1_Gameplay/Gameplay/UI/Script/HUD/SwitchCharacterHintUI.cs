using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// Hiện gợi ý "Tab: đổi nhân vật" trên HUD khi máy này điều khiển nhiều nhân vật (level cần nhiều người hơn số người
    /// trong phòng). Giao diện dựng sẵn trên scene; script chỉ bật/tắt <see cref="_target"/>.
    /// </summary>
    public class SwitchCharacterHintUI : MonoBehaviour
    {
        [SerializeField] private GameObject _target;

        private bool? _shown;

        private void Update()
        {
            bool show = LocalCharacterSwitcher.OwnedCount > 1;
            if (show == _shown) return;
            _shown = show;
            if (_target != null) _target.SetActive(show);
        }
    }
}
