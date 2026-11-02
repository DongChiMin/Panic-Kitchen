using System;
using UnityEngine;

namespace PanicKitchen.Player
{
    // Nhận AnimationEvent nhúng sẵn trong clip chef của Overcooked (OnTrigger / AudioTrigger).
    // Gắn cùng GameObject với Animator của visual, nếu thiếu Unity sẽ báo "AnimationEvent has no receiver".
    // Chưa có hệ thống âm thanh/hiệu ứng nối vào nên chỉ phát lại qua event để dùng sau.
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimationEventReceiver : MonoBehaviour
    {
        public event Action<string> OnAnimationTrigger;
        public event Action<string> OnAudioTrigger;

        // Event trong clip: Impact (chop), FallImpact (trượt ngã), HitBarrier (búa)
        public void OnTrigger(string triggerName) => OnAnimationTrigger?.Invoke(triggerName);

        // Event trong clip: Chop, WashingSplash, DLC_07_Hammer
        public void AudioTrigger(string audioName) => OnAudioTrigger?.Invoke(audioName);
    }
}
