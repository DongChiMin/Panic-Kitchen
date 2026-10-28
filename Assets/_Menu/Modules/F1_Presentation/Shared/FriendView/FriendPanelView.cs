using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public sealed class FriendPanelView : BasePanel
    {
        [SerializeField] private GameObject panelContent;
        [SerializeField] private GameObject background;
        [SerializeField] private GameObject requestBadge;
        [SerializeField] private GameObject requestPendingBadge;
        [SerializeField] private Button friendListButton;
        [SerializeField] private Button addFriendButton;
        [SerializeField] private Button requestButton;
        [SerializeField] private Button exitButton;
        [SerializeField] private TMP_Text tabLabel;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image tabBackground;
        [SerializeField] private Image viewBackground;
        [Header("Tab colors")]
        [SerializeField] private Color friendListColor = new(0.94f, 0.90f, 0.55f);
        [SerializeField] private Color addFriendColor = new(0.6f, 0.85f, 0.65f);
        [SerializeField] private Color requestColor = new(0.65f, 0.75f, 0.95f);

        public Button FriendListButton => friendListButton;
        public Button AddFriendButton => addFriendButton;
        public Button RequestButton => requestButton;
        public Button ExitButton => exitButton;
        private FriendWidgetMode currentMode;
        private bool hasPendingRequests;

        protected override void Awake()
        {
            base.Awake();
            if (panelContent != null) panelContent.SetActive(false);
            if (background != null) background.SetActive(false);
        }

        public void SetRequestBadges(bool hasNewRequests, bool hasPending)
        {
            if (requestBadge != null) requestBadge.SetActive(hasNewRequests);
            hasPendingRequests = hasPending;
            UpdatePendingBadge();
        }

        private void UpdatePendingBadge()
        {
            if (requestPendingBadge != null)
                requestPendingBadge.SetActive(hasPendingRequests && currentMode == FriendWidgetMode.Request);
        }

        public void Select(FriendWidgetMode mode)
        {
            currentMode = mode;
            UpdatePendingBadge();
            Color color = mode switch
            {
                FriendWidgetMode.AddFriend => addFriendColor,
                FriendWidgetMode.Request => requestColor,
                _ => friendListColor
            };
            if (tabBackground != null) tabBackground.color = color;
            if (viewBackground != null) viewBackground.color = color;
            string title = mode switch
            {
                FriendWidgetMode.AddFriend => "Add Friend",
                FriendWidgetMode.Request => "Friend Request",
                _ => "Friend List"
            };
            if (label != null) label.text = title;
            if (tabLabel != null)
            {
                tabLabel.text = title;
            }
            Tint(friendListButton, mode == FriendWidgetMode.FriendList ? color : Color.white);
            Tint(addFriendButton, mode == FriendWidgetMode.AddFriend ? color : Color.white);
            Tint(requestButton, mode == FriendWidgetMode.Request ? color : Color.white);
        }

        private static void Tint(Button button, Color color)
        {
            if (button != null && button.targetGraphic != null) button.targetGraphic.color = color;
        }

        public override void Show()
        {
            base.Show();
            if (background != null) background.SetActive(true);
            if (panelContent != null) panelContent.SetActive(true);
        }

        public override void Hide(System.Action onComplete = null)
        {
            base.Hide(() =>
            {
                if (panelContent != null) panelContent.SetActive(false);
                if (background != null) background.SetActive(false);
                onComplete?.Invoke();
            });
        }
    }
}
