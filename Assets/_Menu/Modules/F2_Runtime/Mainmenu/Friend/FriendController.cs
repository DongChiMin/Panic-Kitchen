using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class FriendController : MonoBehaviour
    {
        public enum FriendTab
        {
            FriendList,
            AddFriend,
            FriendRequest
        }
        
        [SerializeField] private FriendView view;
        [SerializeField] private FriendListMode mode = FriendListMode.Other;
        private AddFriendView _addFriendView;
        private FriendRequestView _friendRequestView;

        private readonly List<GameObject> _boxes = new();
        private MenuRealtimeData _realtimeData;

        public FriendView View => view;
        public FriendListMode Mode { get => mode; set => mode = value; }

        private void Awake()
        {
            if (view == null) view = GetComponent<FriendView>();
            _addFriendView = GetComponentInChildren<AddFriendView>(true);
            _friendRequestView = GetComponentInChildren<FriendRequestView>(true);
        }

        private void OnEnable()
        { 
            _realtimeData = MenuRealtimeData.Instance;
            if (_realtimeData != null) _realtimeData.OnPresenceChanged += HandlePresenceChanged;
            if (view != null && view.BTN_Back != null)
            {
                view.BTN_Back.onClick.RemoveListener(Exit);
                view.BTN_Back.onClick.AddListener(Exit);
            }

            Button addFriendBtn = (view != null && view.BTN_AddFriend != null)
                ? view.BTN_AddFriend
                : transform.Find("Btn_AddFriend")?.GetComponent<Button>();

            if (addFriendBtn != null)
            {
                addFriendBtn.onClick.RemoveListener(OnOpenAddFriendClicked);
                addFriendBtn.onClick.AddListener(OnOpenAddFriendClicked);
            }

            if (view != null && view.BTN_FriendRequest != null)
            {
                view.BTN_FriendRequest.onClick.RemoveListener(OpenFriendRequests);
                view.BTN_FriendRequest.onClick.AddListener(OpenFriendRequests);
            }

            if (_addFriendView != null && _addFriendView.BTN_Back2FL != null)
                _addFriendView.BTN_Back2FL.onClick.AddListener(OnBackToFriendListClicked);

            if (_friendRequestView != null && _friendRequestView.BTN_BackToFriendList != null)
                _friendRequestView.BTN_BackToFriendList.onClick.AddListener(OnBackToFriendListClicked);

            FriendRequestData.Instance.OnNewRequestCountChanged += HandleNewRequestCountChanged;
            RefreshFriendRequestBadge();

            ResetToDefault();
        }

        private void OnDisable()
        { 
            ++_loadRequestId;
            if (_realtimeData != null) _realtimeData.OnPresenceChanged -= HandlePresenceChanged;
            _realtimeData = null;
            if (view != null && view.BTN_Back != null)
            {
                view.BTN_Back.onClick.RemoveListener(Exit);
            }

            Button addFriendBtn = (view != null && view.BTN_AddFriend != null)
                ? view.BTN_AddFriend
                : transform.Find("Btn_AddFriend")?.GetComponent<Button>();

            if (addFriendBtn != null)
            {
                addFriendBtn.onClick.RemoveListener(OnOpenAddFriendClicked);
            }

            if (view != null && view.BTN_FriendRequest != null)
                view.BTN_FriendRequest.onClick.RemoveListener(OpenFriendRequests);

            if (_addFriendView != null && _addFriendView.BTN_Back2FL != null)
                _addFriendView.BTN_Back2FL.onClick.RemoveListener(OnBackToFriendListClicked);

            if (_friendRequestView != null && _friendRequestView.BTN_BackToFriendList != null)
                _friendRequestView.BTN_BackToFriendList.onClick.RemoveListener(OnBackToFriendListClicked);

            if (FriendRequestData.Instance != null)
            {
                FriendRequestData.Instance.OnNewRequestCountChanged -= HandleNewRequestCountChanged;
            }
        }

        public void ChangeTab(FriendTab tab)
        {
            ++_loadRequestId;
            ClearSharedContent();

            if (view != null && view.FriendListPanel != null)
                view.FriendListPanel.SetActive(tab == FriendTab.FriendList);
            if (view != null && view.AddFriendPanel != null)
                view.AddFriendPanel.SetActive(tab == FriendTab.AddFriend);
            if (view != null && view.FriendRequestPanel != null)
                view.FriendRequestPanel.SetActive(tab == FriendTab.FriendRequest);
        }

        public void ResetToDefault()
        {
            ChangeTab(FriendTab.FriendList);
            LoadFriendsAsync();
        }

        public void RefreshFriendRequestBadge()
        {
            if (view != null)
                view.SetFriendRequestBadge(FriendRequestData.Instance != null && FriendRequestData.Instance.NewRequestCount > 0);
        }

        private void OpenFriendRequests()
        {
            ChangeTab(FriendTab.FriendRequest);
            FriendRequestData.Instance?.MarkAsViewed();
            RefreshFriendRequestBadge();
        }

        private void HandleNewRequestCountChanged(int _) => RefreshFriendRequestBadge();

        public void Exit()
        {
            gameObject.SetActive(false);
        }

        private void OnOpenAddFriendClicked()
        {
            Button addFriendBtn = (view != null && view.BTN_AddFriend != null)
                ? view.BTN_AddFriend
                : transform.Find("Btn_AddFriend")?.GetComponent<Button>();

            ChangeTab(FriendTab.AddFriend);
        }

        private void OnBackToFriendListClicked()
        {
            ResetToDefault();
        }

        private int _loadRequestId = 0;

        private void HandlePresenceChanged(string userId)
        {
            if (view != null && view.FriendListPanel != null && view.FriendListPanel.activeInHierarchy)
                LoadFriendsAsync();
        }

        private async void LoadFriendsAsync()
        {
            int currentReq = ++_loadRequestId;
            ClearList();
            var friends = await FriendClient.GetFriendsAsync();
            if (currentReq != _loadRequestId) return;
            ClearList();
            if (friends != null)
            {
                var seenIds = new HashSet<string>();
                foreach (var f in friends)
                {
                    if (f == null || string.IsNullOrEmpty(f.UserId) || f.UserId == UserSession.UserId) continue;
                    if (!seenIds.Add(f.UserId)) continue;

                    PlayerItemMode itemMode = (mode == FriendListMode.Invite) 
                        ? PlayerItemMode.Invite 
                        : ((f.Relationship == "Friend" || string.IsNullOrEmpty(f.Relationship)) ? PlayerItemMode.Friend : PlayerItemMode.Other);

                    SpawnBox(f, itemMode);
                }
            }
        }

        private void SpawnBox(PlayerSearchResultDto data, PlayerItemMode itemMode)
        {
            Transform parent = view != null ? view.FriendListParent : null;
            if (parent == null)
            {
                Debug.LogWarning("Missing prefab or parent for Friend list");
                return;
            }

            var playerItemPrefab = view != null ? view.PlayerItemPrefab : null;
            if (playerItemPrefab == null) return;
            GameObject go = Instantiate(playerItemPrefab, parent);
            
            var controller = go.GetComponent<PlayerItemController>();
            if (controller != null)
            {
                controller.Setup(data, itemMode);
                controller.OnUnFriendClicked += _ => LoadFriendsAsync();
            }
            else
            {
                var viewScript = go.GetComponent<PlayerItemView>();
                if (viewScript != null)
                {
                    viewScript.Bind(data, itemMode);
                }
            }

            _boxes.Add(go);
        }

        private void ClearList()
        {
            foreach (var box in _boxes)
            {
                if (box != null) Destroy(box);
            }
            _boxes.Clear();

            Transform parent = view != null ? view.FriendListParent : null;
            if (parent != null)
            {
                for (int i = parent.childCount - 1; i >= 0; i--)
                {
                    var child = parent.GetChild(i);
                    if (child != null && child.GetComponent<PlayerItemView>() != null)
                    {
                        Destroy(child.gameObject);
                    }
                }
            }
        }

        private void ClearSharedContent()
        {
            var parents = new HashSet<Transform>();
            if (view != null && view.FriendListParent != null) parents.Add(view.FriendListParent);
            if (_addFriendView != null && _addFriendView.SearchResultParent != null) parents.Add(_addFriendView.SearchResultParent);
            if (_friendRequestView != null && _friendRequestView.RequestContent != null) parents.Add(_friendRequestView.RequestContent);

            foreach (var parent in parents)
            {
                for (int i = parent.childCount - 1; i >= 0; i--)
                {
                    var child = parent.GetChild(i);
                    if (child.GetComponent<PlayerItemView>() != null || child.GetComponent<RequestItemView>() != null)
                        Destroy(child.gameObject);
                }
            }
        }

    }
}
