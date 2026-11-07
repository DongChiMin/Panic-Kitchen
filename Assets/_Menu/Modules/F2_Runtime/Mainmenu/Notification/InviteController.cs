using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>
    /// Cột thẻ lời mời ở góc màn hình: tối đa <see cref="maxVisible"/> thẻ (mới nhất ở trên), phần còn lại gom vào "+N".
    /// Thẻ được giữ nguyên khi danh sách đổi (chỉ thêm/bớt thẻ thay đổi) và hết hạn được xử lý tập trung tại đây.
    /// </summary>
    public class InviteController : MonoBehaviour
    {
        [SerializeField] private Transform contentContainer;
        [SerializeField] private GameObject inviteItemPrefab;
        [SerializeField] private GameObject invitePanelView;
        [SerializeField] private int maxVisible = 3;
        [SerializeField] private GameObject moreBadge;
        [SerializeField] private TMP_Text moreBadgeText;

        private readonly Dictionary<string, InviteItemController> _items = new();
        private readonly List<string> _expiring = new();

        public int NewInviteCount => LobbyInviteData.Instance != null ? LobbyInviteData.Instance.Invites.Count : 0;
        public int TotalPendingCount => NewInviteCount;
        public Transform ContentContainer { get => contentContainer; set => contentContainer = value; }
        public GameObject InviteItemPrefab { get => inviteItemPrefab; set => inviteItemPrefab = value; }

        public event Action<int> OnInviteCountChanged;

        private void Awake()
        {
            // The toast has its own raycaster so its buttons work above every menu and lobby panel.
            var overlayCanvas = GetComponent<Canvas>();
            if (overlayCanvas == null) overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 1100;
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
        }

        private void OnEnable()
        {
            if (LobbyInviteData.Instance != null)
                LobbyInviteData.Instance.OnInvitesChanged += RefreshInvites;
            RefreshInvites();
        }

        private void OnDisable()
        {
            if (LobbyInviteData.Instance != null)
                LobbyInviteData.Instance.OnInvitesChanged -= RefreshInvites;
            ClearItems();
        }

        private void Update()
        {
            // Hết hạn tính theo dữ liệu (không phụ thuộc thẻ có đang hiện hay không).
            var data = LobbyInviteData.Instance;
            if (data == null || data.Invites.Count == 0) return;

            _expiring.Clear();
            foreach (var invite in data.Invites)
                if (data.GetRemainingSeconds(invite) <= 0f) _expiring.Add(invite.InviteId);
            foreach (var id in _expiring) _ = data.ExpireAsync(id);
        }

        public void LoadInvites() => RefreshInvites();

        public void MarkAsViewed() { }

        public void RefreshInvites()
        {
            if (contentContainer == null || inviteItemPrefab == null || LobbyInviteData.Instance == null) return;

            var invites = LobbyInviteData.Instance.Invites;
            var alive = new HashSet<string>();
            for (int i = 0; i < invites.Count; i++) alive.Add(invites[i].InviteId);

            // Bỏ thẻ không còn trong danh sách.
            var gone = new List<string>();
            foreach (var pair in _items)
                if (!alive.Contains(pair.Key)) gone.Add(pair.Key);
            foreach (var id in gone)
            {
                if (_items[id] != null) _items[id].PlayOut();
                _items.Remove(id);
            }

            // Thêm thẻ mới / cập nhật thẻ cũ, sắp theo thứ tự danh sách (mới nhất ở trên).
            int hidden = 0;
            for (int i = 0; i < invites.Count; i++)
            {
                var invite = invites[i];
                bool visible = i < maxVisible;
                if (!_items.TryGetValue(invite.InviteId, out var item) || item == null)
                {
                    var go = Instantiate(inviteItemPrefab, contentContainer);
                    item = go.GetComponent<InviteItemController>();
                    _items[invite.InviteId] = item;
                    go.SetActive(visible);
                    item.Setup(invite);
                    if (visible) item.PlayIn();
                }
                else
                {
                    item.Refresh(invite);
                    if (item.gameObject.activeSelf != visible)
                    {
                        item.gameObject.SetActive(visible);
                        if (visible) item.PlayIn();
                    }
                }

                item.transform.SetSiblingIndex(i);
                if (!visible) hidden++;
            }

            if (moreBadge != null)
            {
                moreBadge.SetActive(hidden > 0);
                moreBadge.transform.SetAsLastSibling();
                if (moreBadgeText != null) moreBadgeText.text = hidden == 1 ? "+1 more invite" : $"+{hidden} more invites";
            }

            if (invitePanelView != null && invitePanelView != gameObject)
                invitePanelView.SetActive(invites.Count > 0 || _items.Count > 0);

            OnInviteCountChanged?.Invoke(invites.Count);
        }

        private void ClearItems()
        {
            foreach (var item in _items.Values)
                if (item != null) Destroy(item.gameObject);
            _items.Clear();
        }

        private void OnDestroy() => ClearItems();
    }
}
