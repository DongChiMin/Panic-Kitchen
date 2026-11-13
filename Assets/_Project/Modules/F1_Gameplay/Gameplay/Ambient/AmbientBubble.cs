using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.Ambient
{
    /// <summary>
    /// Trang trí: thỉnh thoảng cho bong bóng suy nghĩ của NPC nhảy lên với một icon ngẫu nhiên.
    /// Hình dạng, animation pop, vị trí do prefab/Animator quyết định — script chỉ chọn icon và bắn trigger.
    /// Không liên quan đơn hàng, không đồng bộ mạng.
    /// </summary>
    public class AmbientBubble : MonoBehaviour
    {
        private static readonly int PopHash = Animator.StringToHash("Pop");

        [SerializeField] private Animator _animator;
        [SerializeField] private Image _icon;
        [SerializeField] private List<Sprite> _sprites = new List<Sprite>();
        [Tooltip("Khoảng nghỉ ngẫu nhiên (giây) giữa hai lần pop.")]
        [SerializeField] private Vector2 _interval = new Vector2(6f, 16f);

        /// <summary>Bật bong bóng ngay với icon chỉ định (dùng cho phản ứng ăn mừng).</summary>
        public void Pop(Sprite icon)
        {
            if (_animator == null || _icon == null || icon == null) return;
            _icon.sprite = icon;
            _animator.SetTrigger(PopHash);
        }

        [Tooltip("Tắt = chỉ pop khi được gọi (dùng cho emote nhân vật).")]
        [SerializeField] private bool _autoPop = true;

        private IEnumerator Start()
        {
            if (!_autoPop) yield break;
            if (_animator == null || _icon == null || _sprites.Count == 0) yield break;
            yield return new WaitForSeconds(Random.Range(0f, _interval.y));
            while (true)
            {
                _icon.sprite = _sprites[Random.Range(0, _sprites.Count)];
                _animator.SetTrigger(PopHash);
                yield return new WaitForSeconds(Random.Range(_interval.x, _interval.y));
            }
        }
    }
}
