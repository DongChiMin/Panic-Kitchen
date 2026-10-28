using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class InviteController : MonoBehaviour
    {
        [SerializeField] private Transform contentContainer;
        [SerializeField] private GameObject inviteItemPrefab;
        [SerializeField] private GameObject invitePanelView;

        private readonly List<GameObject> _spawnedItems = new();
        private GameObject _templateItem;

        public int NewInviteCount => LobbyInviteData.Instance != null ? LobbyInviteData.Instance.Invites.Count : 0;
        public int TotalPendingCount => LobbyInviteData.Instance != null ? LobbyInviteData.Instance.Invites.Count : 0;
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

            if (contentContainer == null)
            {
                contentContainer = transform.Find("Content") ?? transform.Find("Viewport/Content") ?? transform;
            }

            SetupTemplateItem();
        }

        private void OnEnable()
        {
            if (LobbyInviteData.Instance != null)
            {
                LobbyInviteData.Instance.OnInvitesChanged += HandleInvitesUpdated;
            }

            RefreshInvites();
        }

        private void OnDisable()
        {
            if (LobbyInviteData.Instance != null)
                LobbyInviteData.Instance.OnInvitesChanged -= HandleInvitesUpdated;

            ClearSpawnedItems();
        }

        private void SetupTemplateItem()
        {
            if (contentContainer == null) return;

            // If we have children in contentContainer (like mock items in scene), keep the first one as template if no prefab is set
            if (inviteItemPrefab == null && contentContainer.childCount > 0)
            {
                var firstChild = contentContainer.GetChild(0).gameObject;
                // Ensure template has required components
                EnsureItemComponents(firstChild);
                _templateItem = firstChild;
                _templateItem.SetActive(false);

                // Hide or remove other mock items
                for (int i = contentContainer.childCount - 1; i >= 1; i--)
                {
                    Destroy(contentContainer.GetChild(i).gameObject);
                }
            }
        }

        private void EnsureItemComponents(GameObject go)
        {
            if (go == null) return;
            if (go.GetComponent<InviteItemView>() == null)
            {
                var view = go.AddComponent<InviteItemView>();
                view.AutoFindReferences();
            }
            if (go.GetComponent<InviteItemController>() == null)
            {
                go.AddComponent<InviteItemController>();
            }
        }

        public void LoadInvites()
        {
            RefreshInvites();
        }

        public void RefreshInvites()
        {
            ClearSpawnedItems();

            if (LobbyInviteData.Instance == null) return;

            var invites = LobbyInviteData.Instance.Invites;
            if (invites != null)
            {
                foreach (var inv in invites)
                {
                    SpawnInviteItem(inv);
                }
            }

            OnInviteCountChanged?.Invoke(invites.Count);
            if (invitePanelView != null && invitePanelView != gameObject)
                invitePanelView.SetActive(invites.Count > 0);
        }

        public void MarkAsViewed()
        {
        }

        private void HandleInvitesUpdated()
        {
            RefreshInvites();
        }

        private GameObject SpawnInviteItem(LobbyInviteDto dto)
        {
            if (contentContainer == null) return null;

            GameObject prefabToUse = inviteItemPrefab != null ? inviteItemPrefab : _templateItem;
            if (prefabToUse == null) return null;

            var itemObj = Instantiate(prefabToUse, contentContainer);
            itemObj.SetActive(true);
            _spawnedItems.Add(itemObj);

            EnsureItemComponents(itemObj);

            var itemCtrl = itemObj.GetComponent<InviteItemController>();
            if (itemCtrl != null)
            {
                itemCtrl.Setup(dto);
            }

            return itemObj;
        }

        private void ClearSpawnedItems()
        {
            foreach (var item in _spawnedItems)
            {
                if (item != null)
                {
                    item.SetActive(false);
                    Destroy(item);
                }
            }
            _spawnedItems.Clear();
        }

        private void OnDestroy()
        {
            ClearSpawnedItems();
        }
    }
}
