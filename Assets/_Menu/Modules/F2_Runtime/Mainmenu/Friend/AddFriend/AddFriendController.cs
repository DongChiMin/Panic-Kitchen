using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;

namespace PanicKitchen.Menu.Runtime
{
    public class AddFriendController : MonoBehaviour
    {
        [SerializeField] private AddFriendView view;
        [SerializeField] private FriendListMode mode = FriendListMode.Other;

        private readonly List<GameObject> _boxes = new();
        private MenuRealtimeData _realtimeData;
        private string _lastQuery;
        private int _loadRequestId;

        public AddFriendView View => view;
        public FriendListMode Mode { get => mode; set => mode = value; }
        private void Awake()
        {
            if (view == null) view = GetComponent<AddFriendView>();
        }

        private void OnEnable()
        {
            _lastQuery = null;
            _realtimeData = MenuRealtimeData.Instance;
            if (_realtimeData != null) _realtimeData.OnPresenceChanged += HandlePresenceChanged;
            if (view != null)
            {
                if (view.BTN_Back2FL != null)
                    view.BTN_Back2FL.onClick.AddListener(OnBackClicked);

                if (view.BTN_Search != null)
                    view.BTN_Search.onClick.AddListener(OnSearchClicked);

                if (view.IF_SearchBar != null)
                {
                    view.IF_SearchBar.onSubmit.AddListener(OnSearchSubmitted);
                    view.IF_SearchBar.text = "";
                }
            }

            ClearList();
        }

        private void OnDisable()
        {
            ++_loadRequestId;
            if (_realtimeData != null) _realtimeData.OnPresenceChanged -= HandlePresenceChanged;
            _realtimeData = null;
            if (view != null)
            {
                if (view.BTN_Back2FL != null)
                    view.BTN_Back2FL.onClick.RemoveListener(OnBackClicked);

                if (view.BTN_Search != null)
                    view.BTN_Search.onClick.RemoveListener(OnSearchClicked);

                if (view.IF_SearchBar != null)
                    view.IF_SearchBar.onSubmit.RemoveListener(OnSearchSubmitted);
            }
        }

        private void OnBackClicked()
        {
            GetComponentInParent<FriendController>(true)?.ChangeTab(FriendController.FriendTab.FriendList);
        }

        private void OnSearchSubmitted(string _)
        {
            OnSearchClicked();
        }

        private void OnSearchClicked()
        {
            if (view != null && view.IF_SearchBar != null)
            {
                string query = view.IF_SearchBar.text;
                if (!string.IsNullOrEmpty(query))
                {
                    LoadSearchAsync(query);
                }
            }
        }

        private async void LoadSearchAsync(string query)
        {
            _lastQuery = query;
            int requestId = ++_loadRequestId;
            var results = await FriendClient.SearchPlayersAsync(query);
            if (requestId != _loadRequestId || !isActiveAndEnabled) return;
            ClearList();
            if (results != null)
            {
                foreach (var r in results)
                {
                    if (r != null && r.UserId == UserSession.UserId) continue;

                    PlayerItemMode itemMode = (mode == FriendListMode.Invite)
                        ? PlayerItemMode.Invite
                        : (r.Relationship == "Friend" ? PlayerItemMode.Friend : PlayerItemMode.Other);

                    SpawnBox(r, itemMode);
                }
            }
        }

        private void HandlePresenceChanged(string userId)
        {
            if (!string.IsNullOrEmpty(_lastQuery)) LoadSearchAsync(_lastQuery);
        }

        private void SpawnBox(PlayerSearchResultDto data, PlayerItemMode itemMode)
        {
            Transform parent = view != null ? view.SearchResultParent : null;
            var playerItemPrefab = view != null ? view.PlayerItemPrefab : null;
            if (parent == null || playerItemPrefab == null)
            {
                Debug.LogWarning("Missing prefab or parent for Search result list");
                return;
            }

            GameObject go = Instantiate(playerItemPrefab, parent);

            var controller = go.GetComponent<PlayerItemController>();
            if (controller != null)
            {
                controller.Setup(data, itemMode);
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
        }
    }
}
