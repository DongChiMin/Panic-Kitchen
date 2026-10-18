using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;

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
        [SerializeField] private MenuPanelEvent friendPanelEvent;
        [SerializeField] private FriendListMode mode = FriendListMode.Other;
        private FriendTab _currentTab = FriendTab.FriendList;
        private FriendTab? _queuedTab;
        private bool _tabVisible;
        private bool _changingTab;
        private System.Action _closeTabOnComplete;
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

            if (_friendRequestView != null && _friendRequestView.BTN_BackToFriendList != null)
                _friendRequestView.BTN_BackToFriendList.onClick.AddListener(OnBackToFriendListClicked);

            FriendRequestData.Instance.OnNewRequestCountChanged += HandleNewRequestCountChanged;
            RefreshFriendRequestBadge();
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

            if (_friendRequestView != null && _friendRequestView.BTN_BackToFriendList != null)
                _friendRequestView.BTN_BackToFriendList.onClick.RemoveListener(OnBackToFriendListClicked);

            if (FriendRequestData.Instance != null)
            {
                FriendRequestData.Instance.OnNewRequestCountChanged -= HandleNewRequestCountChanged;
            }
        }

        public void ChangeTab(FriendTab tab)
        {
            if (_changingTab)
            {
                _queuedTab = tab;
                return;
            }

            if (!_tabVisible)
            {
                _currentTab = tab;
                _tabVisible = true;
                OpenTab(tab);
                return;
            }

            if (_currentTab == tab) return;
            _changingTab = true;
            CloseTab(_currentTab, () =>
            {
                PrepareForTabSwitch();
                _currentTab = tab;
                OpenTab(tab);
                _changingTab = false;
                if (_closeTabOnComplete != null)
                {
                    var callback = _closeTabOnComplete;
                    _closeTabOnComplete = null;
                    _queuedTab = null;
                    CloseCurrentTab(callback);
                }
                else if (_queuedTab.HasValue)
                {
                    var queued = _queuedTab.Value;
                    _queuedTab = null;
                    ChangeTab(queued);
                }
            });
        }

        public void CloseCurrentTab(System.Action onComplete)
        {
            if (_changingTab)
            {
                _closeTabOnComplete += onComplete;
                return;
            }
            if (!_tabVisible)
            {
                onComplete?.Invoke();
                return;
            }
            _tabVisible = false;
            CloseTab(_currentTab, () =>
            {
                PrepareForTabSwitch();
                onComplete?.Invoke();
            });
        }

        private GameObject PanelFor(FriendTab tab) => tab switch
        {
            FriendTab.AddFriend => view != null ? view.AddFriendPanel : null,
            FriendTab.FriendRequest => view != null ? view.FriendRequestPanel : null,
            _ => view != null ? view.FriendListPanel : null
        };

        private void OpenTab(FriendTab tab)
        {
            GameObject panel = PanelFor(tab);
            if (panel == null) return;
            panel.SetActive(true);
            panel.GetComponent<FriendTabView>()?.Show();
            if (tab == FriendTab.FriendList) RefreshFriendList();
        }

        private void CloseTab(FriendTab tab, System.Action onComplete)
        {
            void Complete()
            {
                GameObject panel = PanelFor(tab);
                if (panel != null) panel.SetActive(false);
                onComplete?.Invoke();
            }

            FriendTabView tabView = PanelFor(tab)?.GetComponent<FriendTabView>();
            if (tabView != null && tabView.gameObject.activeSelf)
                tabView.Hide(Complete);
            else
                Complete();
        }

        public void ResetToDefault()
        {
            ChangeTab(FriendTab.FriendList);
        }

        public void PrepareForTabSwitch()
        {
            ++_loadRequestId;
            ClearSharedContent();
        }

        public void RefreshFriendList() => LoadFriendsAsync();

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
            friendPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close));
        }

        private void OnOpenAddFriendClicked()
        {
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
                    {
                        child.gameObject.SetActive(false);
                        Destroy(child.gameObject);
                    }
                }
            }
        }

    }
}
