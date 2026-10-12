using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class AddFriendController : MonoBehaviour
    {
        [SerializeField] private AddFriendView view;
        [SerializeField] private FriendListMode mode = FriendListMode.Other;
        [SerializeField] private PanelController panelController;

        [Header("List Settings")]
        [SerializeField] private Transform searchResultParent;
        [SerializeField] private GameObject playerItemPrefab;

        private readonly List<GameObject> _boxes = new();

        public AddFriendView View => view;
        public FriendListMode Mode { get => mode; set => mode = value; }
        public event Action OnBack;

        private void Awake()
        {
            var parentBtn = transform.parent != null ? transform.parent.GetComponentInParent<Button>() : null;
            if (parentBtn != null && parentBtn.gameObject != gameObject)
            {
                transform.SetParent(parentBtn.transform.parent, true);
            }

            if (view == null) view = GetComponent<AddFriendView>();
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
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
            gameObject.SetActive(false);
            OnBack?.Invoke();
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
            ClearList();
            var results = await FriendClient.SearchPlayersAsync(query);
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

        private void SpawnBox(PlayerSearchResultDto data, PlayerItemMode itemMode)
        {
            Transform parent = searchResultParent != null ? searchResultParent : (view != null ? view.SearchResultParent : null);
            if (playerItemPrefab == null || parent == null)
            {
                Debug.LogWarning("Missing prefab or parent for Search result list");
                return;
            }

            GameObject go = Instantiate(playerItemPrefab, parent);

            var controller = go.GetComponent<PlayerItemController>();
            if (controller != null)
            {
                controller.Setup(data, itemMode, panelController);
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
