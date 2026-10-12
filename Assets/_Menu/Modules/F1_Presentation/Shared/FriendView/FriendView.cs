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

        [Header("Button")]
        [SerializeField] private Button btn_back;
        [SerializeField] private Button btn_addFriend;

        public Transform FriendListParent => friendListParent;
        public Button BTN_Back => btn_back;
        public Button BTN_AddFriend => btn_addFriend;
    }
}
