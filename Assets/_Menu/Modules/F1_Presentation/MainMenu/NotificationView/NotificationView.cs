using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public class NotificationView : MonoBehaviour
    {
        [Header("Tab")]
        [SerializeField] private GameObject friendRequest;
        [SerializeField] private GameObject inviteLobby;

        [Header("Content")]
        [SerializeField] private Transform content_friendRequest;
        [SerializeField] private Transform content_inviteLobby;

        [Header("Badge")]
        [SerializeField] private Image img_nfBadge;
        [SerializeField] private Image img_frBadge;
        [SerializeField] private Image img_ilBadge;

        [Header("Button")]
        [SerializeField] private Button btn_back;
        [SerializeField] private Button btn_friendRequest;
        [SerializeField] private Button btn_inviteLobby;

        public Button Btn_Back => btn_back;
        public Button Btn_FriendRequest => btn_friendRequest;
        public Button Btn_InviteLobby => btn_inviteLobby;
        public GameObject FriendRequestTab => friendRequest;
        public GameObject InviteLobbyTab => inviteLobby;
        public Transform Content_FriendRequest => content_friendRequest;
        public Transform Content_InviteLobby => content_inviteLobby;

        public void SetTab(bool isFriendRequest)
        {
            if (friendRequest != null) friendRequest.SetActive(isFriendRequest);
            if (inviteLobby != null) inviteLobby.SetActive(!isFriendRequest);
        }

        public void SwapTab()
        {
            if (friendRequest != null && inviteLobby != null)
            {
                bool showRequest = !friendRequest.activeSelf;
                SetTab(showRequest);
            }
        }

        public void SetNewNotification(int newFRCount, int newILCount)
        {
            if (img_frBadge != null) img_frBadge.gameObject.SetActive(newFRCount > 0);
            if (img_ilBadge != null) img_ilBadge.gameObject.SetActive(newILCount > 0);
            if (img_nfBadge != null) img_nfBadge.gameObject.SetActive(newFRCount > 0 || newILCount > 0);
        }
    }
}
