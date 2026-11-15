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
        [Tooltip("Chấm đỏ trên tab Friend List: có người vừa đồng ý kết bạn.")]
        [SerializeField] private GameObject friendListBadge;
        [SerializeField] private Button friendListButton;
        [SerializeField] private Button addFriendButton;
        [SerializeField] private Button requestButton;
        [SerializeField] private Button exitButton;
        [SerializeField] private TMP_Text tabLabel;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image tabBackground;
        [SerializeField] private Image viewBackground;
        [Header("Tab states (active tab nổi lên, nối liền với nội dung)")]
        [SerializeField] private Sprite activeTabSprite;
        [SerializeField] private SpriteState activeTabState;
        [SerializeField] private Sprite inactiveTabSprite;
        [SerializeField] private SpriteState inactiveTabState;
        [SerializeField] private float activeTabHeight = 84f;
        [SerializeField] private float inactiveTabHeight = 68f;
        [SerializeField, Range(0f, 1f)] private float inactiveLabelAlpha = 0.7f;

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

        public void SetNewFriendBadge(bool visible)
        {
            if (friendListBadge != null) friendListBadge.SetActive(visible);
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
            // Tiêu đề tab đã nằm trên chính nút tab; các field label/tabLabel cũ chỉ còn dùng nếu prefab vẫn có.
            string title = mode switch
            {
                FriendWidgetMode.AddFriend => "Add Friend",
                FriendWidgetMode.Request => "Friend Request",
                _ => "Friend List"
            };
            if (label != null) label.text = title;
            if (tabLabel != null) tabLabel.text = title;
            ApplyTab(friendListButton, mode == FriendWidgetMode.FriendList);
            ApplyTab(addFriendButton, mode == FriendWidgetMode.AddFriend);
            ApplyTab(requestButton, mode == FriendWidgetMode.Request);
        }

        private void ApplyTab(Button button, bool active)
        {
            if (button == null) return;
            if (button.targetGraphic is Image image)
            {
                var sprite = active ? activeTabSprite : inactiveTabSprite;
                if (sprite != null) image.sprite = sprite;
                image.color = Color.white;
            }
            button.spriteState = active ? activeTabState : inactiveTabState;
            // Chữ/icon của tab chưa chọn nhạt đi theo nền vàng nhạt (bỏ qua Badge đỏ).
            foreach (Transform child in button.transform)
            {
                if (child.name == "Badge" || !child.TryGetComponent(out Graphic graphic)) continue;
                var c = graphic.color;
                c.a = active ? 1f : inactiveLabelAlpha;
                graphic.color = c;
            }
            if (button.transform is RectTransform rect)
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, active ? activeTabHeight : inactiveTabHeight);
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
