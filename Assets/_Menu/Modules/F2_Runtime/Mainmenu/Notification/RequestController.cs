using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class RequestController : MonoBehaviour
    {
        [SerializeField] private Transform contentContainer;
        [SerializeField] private GameObject requestItemPrefab;
        [SerializeField] private PanelController panelController;

        private readonly List<GameObject> _spawnedItems = new();

        public int NewRequestCount => NotificationData.Instance != null ? NotificationData.Instance.NewRequestCount : 0;
        public int TotalPendingCount => NotificationData.Instance != null ? NotificationData.Instance.TotalPendingRequests : 0;
        public Transform ContentContainer { get => contentContainer; set => contentContainer = value; }

        public event Action<int, int> OnRequestCountChanged;

        private void Awake()
        {
            if (panelController == null)
                panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);

            if (contentContainer == null)
            {
                var notifView = GetComponentInParent<NotificationView>(true);
                if (notifView != null && notifView.Content_FriendRequest != null)
                {
                    contentContainer = notifView.Content_FriendRequest;
                }
                else
                {
                    contentContainer = transform.Find("Content") ?? transform.Find("Viewport/Content") ?? transform;
                }
            }
        }

        private void OnEnable()
        {
            if (NotificationData.Instance != null)
            {
                NotificationData.Instance.OnFriendRequestsUpdated += RefreshRequestsUI;
                NotificationData.Instance.OnRequestCountChanged += HandleRequestCountChanged;
            }

            RefreshRequestsUI();
        }

        private void OnDisable()
        {
            if (NotificationData.Instance != null)
            {
                NotificationData.Instance.OnFriendRequestsUpdated -= RefreshRequestsUI;
                NotificationData.Instance.OnRequestCountChanged -= HandleRequestCountChanged;
            }

            ClearSpawnedItems();
        }

        public async Task RefreshRequestsAsync()
        {
            if (NotificationData.Instance != null)
            {
                await NotificationData.Instance.RefreshFriendRequestsAsync();
            }
            RefreshRequestsUI();
        }

        public void RefreshRequestsUI()
        {
            ClearSpawnedItems();

            if (NotificationData.Instance == null) return;

            var requests = NotificationData.Instance.FriendRequests;
            if (requests != null)
            {
                foreach (var req in requests)
                {
                    SpawnRequestItem(req);
                }
            }

            OnRequestCountChanged?.Invoke(NotificationData.Instance.NewRequestCount, NotificationData.Instance.TotalPendingRequests);
        }

        public void MarkAsViewed()
        {
            if (NotificationData.Instance != null)
            {
                NotificationData.Instance.MarkFriendRequestsAsViewed();
            }
        }

        public void AddRealtimeRequest(FriendRequestDto request)
        {
            if (NotificationData.Instance != null)
            {
                NotificationData.Instance.AddRealtimeFriendRequest(request);
            }
        }

        private void HandleRequestCountChanged(int newCount, int totalPending)
        {
            OnRequestCountChanged?.Invoke(newCount, totalPending);
        }

        private GameObject SpawnRequestItem(FriendRequestDto dto)
        {
            if (contentContainer == null || requestItemPrefab == null) return null;

            var itemObj = Instantiate(requestItemPrefab, contentContainer);
            _spawnedItems.Add(itemObj);

            var itemCtrl = itemObj.GetComponent<RequestItemController>();
            if (itemCtrl != null)
            {
                itemCtrl.Setup(dto, panelController);
            }

            return itemObj;
        }

        private void ClearSpawnedItems()
        {
            foreach (var item in _spawnedItems)
            {
                if (item != null)
                {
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
