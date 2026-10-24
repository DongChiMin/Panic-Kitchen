using UnityEngine;

namespace PanicKitchen.UI
{
    public class PlayerReadyItem : MonoBehaviour
    {
        [Header("Debug")]
        [SerializeField] private ulong _clientId;
        [SerializeField] private GameObject _readyIcon;

        public void Setup(ulong clientId)
        {
            _clientId = clientId;
            _readyIcon.SetActive(false);
        }

        public void SetReady(bool isReady)
        {
            _readyIcon.SetActive(isReady);
        }
    }
}
