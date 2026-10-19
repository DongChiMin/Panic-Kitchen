using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public class FriendRequestView : MonoBehaviour
    {
        [Header("List")]
        [SerializeField] private Transform requestContent;
        [SerializeField] private GameObject requestItemPrefab;

        [Header("Navigation")]
        [SerializeField] private Button btn_backToFriendList;

        public Transform RequestContent => requestContent;
        public GameObject RequestItemPrefab => requestItemPrefab;
        public Button BTN_BackToFriendList => btn_backToFriendList;
    }
}
