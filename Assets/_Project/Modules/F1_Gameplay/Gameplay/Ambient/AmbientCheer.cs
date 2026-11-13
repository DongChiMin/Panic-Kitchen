using System.Collections;
using PanicKitchen.Feel;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Gameplay.Ambient
{
    /// <summary>
    /// NPC trang trí ăn mừng: một phần ngẫu nhiên khách nhảy lên khi giao đúng món, tất cả ăn mừng khi hết giờ.
    /// Animation nhảy là trigger "Cheer" trên Animator của prefab; script chỉ chọn lúc nào bắn.
    /// </summary>
    public class AmbientCheer : MonoBehaviour
    {
        private static readonly int CheerHash = Animator.StringToHash("Cheer");

        [SerializeField] private Animator _animator;
        [SerializeField] private AmbientBubble _bubble;
        [SerializeField] private Sprite _cheerIcon;
        [SerializeField, Range(0f, 1f)] private float _correctDeliveryChance = 0.3f;
        [SerializeField] private Vector2 _delayRange = new Vector2(0f, 0.6f);

        private OrderManager _orders;

        private void OnEnable() => GameFeelEvents.Raised += HandleRaised;

        private void OnDisable()
        {
            GameFeelEvents.Raised -= HandleRaised;
            if (_orders != null) _orders.OnCorrectOrderDelivered -= HandleCorrect;
            _orders = null;
        }

        private IEnumerator Start()
        {
            while (OrderManager.Instance == null) yield return null;
            _orders = OrderManager.Instance;
            _orders.OnCorrectOrderDelivered += HandleCorrect;
        }

        private void HandleCorrect(DishSO dish)
        {
            if (Random.value <= _correctDeliveryChance) StartCoroutine(Cheer());
        }

        private void HandleRaised(FeelEvent feelEvent, Vector3 position, int sourceId)
        {
            if (feelEvent == FeelEvent.TimeUp) StartCoroutine(Cheer());
        }

        private IEnumerator Cheer()
        {
            yield return new WaitForSeconds(Random.Range(_delayRange.x, _delayRange.y));
            if (_animator != null) _animator.SetTrigger(CheerHash);
            if (_bubble != null) _bubble.Pop(_cheerIcon);
        }
    }
}
