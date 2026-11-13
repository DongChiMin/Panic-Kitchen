using System;
using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Feel;
using PanicKitchen.Gameplay.Ambient;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Gameplay.Feel
{
    /// <summary>
    /// Biểu cảm nhân vật qua bong bóng emote trên đầu: phản ứng với đơn hàng (đúng / sai / hết hạn) và với những việc
    /// diễn ra gần nhân vật (nấu xong, cháy, thái, rửa...). Bảng "sự kiện → emote" cấu hình ngay trên prefab; bong bóng
    /// (canvas + animator pop) cũng dựng sẵn trên prefab và dùng lại <see cref="AmbientBubble"/>. Chỉ trình diễn.
    /// </summary>
    public class PlayerEmoteBubble : MonoBehaviour
    {
        public enum OrderKind { Correct, Wrong, Expired }

        [Serializable]
        public struct FeelReaction
        {
            public FeelEvent feel;
            public Sprite icon;
            [Tooltip("0 = mọi nhân vật đều phản ứng; > 0 = chỉ khi sự kiện xảy ra trong bán kính này.")]
            public float nearRadius;
        }

        [Serializable]
        public struct OrderReaction
        {
            public OrderKind kind;
            public Sprite icon;
        }

        [SerializeField] private AmbientBubble _bubble;
        [SerializeField] private List<FeelReaction> _feelReactions = new List<FeelReaction>();
        [SerializeField] private List<OrderReaction> _orderReactions = new List<OrderReaction>();
        [Tooltip("Tối thiểu giữa hai lần hiện emote (giây) để không spam.")]
        [SerializeField] private float _cooldown = 2.2f;

        private OrderManager _orders;
        private float _nextAllowed;

        private void OnEnable() => GameFeelEvents.Raised += HandleFeel;

        private void OnDisable()
        {
            GameFeelEvents.Raised -= HandleFeel;
            if (_orders != null)
            {
                _orders.OnCorrectOrderDelivered -= HandleCorrect;
                _orders.OnWrongOrderDelivered -= HandleWrong;
                _orders.OnOrderExpired -= HandleExpired;
            }
            _orders = null;
        }

        private IEnumerator Start()
        {
            while (OrderManager.Instance == null) yield return null;
            _orders = OrderManager.Instance;
            _orders.OnCorrectOrderDelivered += HandleCorrect;
            _orders.OnWrongOrderDelivered += HandleWrong;
            _orders.OnOrderExpired += HandleExpired;
        }

        private void HandleCorrect(DishSO dish) => ShowOrder(OrderKind.Correct);
        private void HandleWrong() => ShowOrder(OrderKind.Wrong);
        private void HandleExpired(DishSO dish) => ShowOrder(OrderKind.Expired);

        private void ShowOrder(OrderKind kind)
        {
            foreach (OrderReaction r in _orderReactions)
            {
                if (r.kind == kind) { Show(r.icon); return; }
            }
        }

        private void HandleFeel(FeelEvent feelEvent, Vector3 position, int sourceId)
        {
            foreach (FeelReaction r in _feelReactions)
            {
                if (r.feel != feelEvent) continue;
                if (r.nearRadius > 0f && (position - transform.position).sqrMagnitude > r.nearRadius * r.nearRadius) continue;
                Show(r.icon);
                return;
            }
        }

        private void Show(Sprite icon)
        {
            if (_bubble == null || icon == null || Time.unscaledTime < _nextAllowed) return;
            _nextAllowed = Time.unscaledTime + _cooldown;
            _bubble.Pop(icon);
        }
    }
}
