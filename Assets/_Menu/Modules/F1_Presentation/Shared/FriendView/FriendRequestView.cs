using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public class FriendRequestView : MonoBehaviour
    {
        [SerializeField] private Button btnBackToFriendList;
        [SerializeField] private Transform requestContent;
        [SerializeField] private GameObject requestItemPrefab;

        public Button BTN_BackToFriendList => btnBackToFriendList;
        public Transform RequestContent => requestContent != null ? requestContent : transform;
        public GameObject RequestItemPrefab => requestItemPrefab;
    }
}
