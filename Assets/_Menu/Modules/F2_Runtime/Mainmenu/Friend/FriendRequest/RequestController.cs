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
        [SerializeField] private FriendRequestView view;

        private readonly List<GameObject> _spawnedItems = new();

        public int NewRequestCount => FriendRequestData.Instance != null ? FriendRequestData.Instance.NewRequestCount : 0;
        public int TotalPendingCount => FriendRequestData.Instance != null ? FriendRequestData.Instance.Requests.Count : 0;
        public FriendRequestView View => view;

        public event Action<int, int> OnRequestCountChanged;

        private void Awake()
        {
            if (view == null) view = GetComponent<FriendRequestView>();
        }

        private void OnEnable()
        {
            if (FriendRequestData.Instance != null)
            {
                FriendRequestData.Instance.OnRequestsChanged += RefreshRequestsUI;
                FriendRequestData.Instance.OnNewRequestCountChanged += HandleRequestCountChanged;
            }

            RefreshRequestsUI();
        }

        private void OnDisable()
        {
            if (FriendRequestData.Instance != null)
            {
                FriendRequestData.Instance.OnRequestsChanged -= RefreshRequestsUI;
                FriendRequestData.Instance.OnNewRequestCountChanged -= HandleRequestCountChanged;
            }

            ClearSpawnedItems();
        }

        public async Task RefreshRequestsAsync()
        {
            if (FriendRequestData.Instance != null)
            {
                await FriendRequestData.Instance.RefreshAsync();
            }
            RefreshRequestsUI();
        }

        public void RefreshRequestsUI()
        {
            ClearSpawnedItems();

            if (FriendRequestData.Instance == null) return;

            var requests = FriendRequestData.Instance.Requests;
            if (requests != null)
            {
                foreach (var req in requests)
                {
                    SpawnRequestItem(req);
                }
            }

            OnRequestCountChanged?.Invoke(FriendRequestData.Instance.NewRequestCount, FriendRequestData.Instance.Requests.Count);
        }

        public void MarkAsViewed()
        {
            if (FriendRequestData.Instance != null)
            {
                FriendRequestData.Instance.MarkAsViewed();
            }
        }

        public void AddRealtimeRequest(FriendRequestDto request)
        {
            if (FriendRequestData.Instance != null)
            {
                FriendRequestData.Instance.AddRealtime(request);
            }
        }

        private void HandleRequestCountChanged(int newCount)
        {
            OnRequestCountChanged?.Invoke(newCount, TotalPendingCount);
        }

        private GameObject SpawnRequestItem(FriendRequestDto dto)
        {
            if (view == null || view.RequestContent == null || view.RequestItemPrefab == null) return null;

            var itemObj = Instantiate(view.RequestItemPrefab, view.RequestContent);
            _spawnedItems.Add(itemObj);

            var itemCtrl = itemObj.GetComponent<RequestItemController>();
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
