using System;
using System.Collections.Generic;
using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class LobbyInviteController : MonoBehaviour
    {
        [Header("View & Navigation")]
        [SerializeField] private LobbyInviteView view;
        [SerializeField] private PanelController panelController;

        [Header("List Settings")]
        private PlayerItemMode mode;
        [SerializeField] private Transform content;
        [SerializeField] private GameObject playerItemPrefab;

        private readonly List<GameObject> _spawnedItems = new();

        public LobbyInviteView View => view;
        public PlayerItemMode Mode { get => mode; set => mode = value; }

        private void Awake()
        {
            if (view == null) view = GetComponent<LobbyInviteView>();
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
            if (content == null && view != null) content = view.Content;
            if (view != null) mode = view.Mode;
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<LobbyInviteView>();
            if (content == null && view != null) content = view.Content;

            if (view != null)
            {
                mode = view.Mode;

                if (view.Btn_Search != null)
                {
                    view.Btn_Search.onClick.RemoveListener(OnSearchClicked);
                    view.Btn_Search.onClick.AddListener(OnSearchClicked);
                }

                if (view.IF_Search != null)
                {
                    view.IF_Search.onSubmit.RemoveListener(OnSearchSubmitted);
                    view.IF_Search.onSubmit.AddListener(OnSearchSubmitted);
                    view.IF_Search.text = string.Empty;
                }

                if (view.Btn_Exit != null)
                {
                    view.Btn_Exit.onClick.RemoveListener(OnExitClicked);
                    view.Btn_Exit.onClick.AddListener(OnExitClicked);
                }
            }

            ClearList();
        }

        private void OnDisable()
        {
            if (view != null)
            {
                if (view.Btn_Search != null) view.Btn_Search.onClick.RemoveListener(OnSearchClicked);
                if (view.IF_Search != null) view.IF_Search.onSubmit.RemoveListener(OnSearchSubmitted);
                if (view.Btn_Exit != null) view.Btn_Exit.onClick.RemoveListener(OnExitClicked);
            }

            ClearList();
        }

        private void OnExitClicked()
        {
            if (panelController != null)
            {
                panelController.SetOnLobbyMenu(LobbyMenu.Lobby);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void OnSearchClicked()
        {
            string keyword = view != null && view.IF_Search != null ? view.IF_Search.text.Trim() : string.Empty;
            SearchUsers(keyword);
        }

        private void OnSearchSubmitted(string keyword)
        {
            SearchUsers(keyword?.Trim());
        }

        private async void SearchUsers(string keyword)
        {
            ClearList();

            if (string.IsNullOrWhiteSpace(keyword))
            {
                return;
            }

            var results = await FriendClient.SearchPlayersAsync(keyword);
            if (results != null)
            {
                foreach (var p in results)
                {
                    if (p != null && p.UserId != UserSession.UserId && IsAvailableForInvite(p.Status))
                    {
                        SpawnPlayerItem(p);
                    }
                }
            }
        }

        private bool IsAvailableForInvite(string status)
        {
            if (string.IsNullOrEmpty(status)) return false;
            return status.Equals("Online", StringComparison.OrdinalIgnoreCase)
                || status.Equals("In Lobby", StringComparison.OrdinalIgnoreCase)
                || status.Equals("InLobby", StringComparison.OrdinalIgnoreCase);
        }

        private void SpawnPlayerItem(PlayerSearchResultDto data)
        {
            Transform parent = content != null ? content : (view != null ? view.Content : null);
            if (playerItemPrefab == null || parent == null) return;

            GameObject item = Instantiate(playerItemPrefab, parent);
            _spawnedItems.Add(item);

            PlayerItemMode activeMode = (view != null) ? view.Mode : mode;

            var controller = item.GetComponent<PlayerItemController>();
            if (controller != null)
            {
                controller.Setup(data, activeMode, panelController);
                controller.OnInviteClicked += HandleInviteClicked;
            }
            else
            {
                var itemView = item.GetComponent<PlayerItemView>();
                if (itemView != null)
                {
                    itemView.Bind(data, activeMode);
                }
            }
        }

        private void HandleInviteClicked(PlayerItemView item)
        {
            if (item == null || item.Data == null) return;
            Debug.Log($"[LobbyInviteController] Invite clicked for {item.Data.FullName} ({item.Data.UserId}).");
        }

        private void ClearList()
        {
            foreach (var item in _spawnedItems)
            {
                if (item != null) Destroy(item);
            }
            _spawnedItems.Clear();

            Transform parent = content != null ? content : (view != null ? view.Content : null);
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
    }
}
