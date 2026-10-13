using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace PanicKitchen.Menu.Presentation
{
    public enum FriendListMode
    {
        Other,
        Invite
    }

    public class FriendView : MonoBehaviour
    {
        [Header("View")]
        [SerializeField] private Transform friendListParent;
        [SerializeField] private GameObject playerItemPrefab;
        [SerializeField] private GameObject friendListPanel;
        [SerializeField] private GameObject addFriendPanel;
        [SerializeField] private GameObject friendRequestPanel;

        [Header("Button")]
        [SerializeField] private Button btn_back;
        [SerializeField] private Button btn_addFriend;
        [SerializeField] private Button btn_friendRequest;

        [Header("Friend Request")]
        [SerializeField] private GameObject friendRequestBadge;
        [SerializeField] private GameObject friendRequestButtonBadge;

        public Transform FriendListParent => friendListParent;
        public GameObject PlayerItemPrefab => playerItemPrefab;
        public GameObject FriendListPanel => friendListPanel;
        public GameObject AddFriendPanel => addFriendPanel;
        public GameObject FriendRequestPanel => friendRequestPanel;
        public Button BTN_Back => btn_back;
        public Button BTN_AddFriend => btn_addFriend;
        public Button BTN_FriendRequest => btn_friendRequest;

        public void SetFriendRequestBadge(bool visible)
        {
            if (friendRequestBadge != null) friendRequestBadge.SetActive(visible);
            if (friendRequestButtonBadge != null) friendRequestButtonBadge.SetActive(visible);
        }
    }
}
