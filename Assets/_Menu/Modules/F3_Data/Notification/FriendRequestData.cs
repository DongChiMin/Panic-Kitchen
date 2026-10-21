using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using PanicKitchen.Core;

namespace PanicKitchen.Menu.Data
{
    public class FriendRequestData : Singleton<FriendRequestData>
    {
        private readonly List<FriendRequestDto> _requests = new();
        public IReadOnlyList<FriendRequestDto> Requests => _requests;

        public int NewRequestCount { get; private set; }
        public event Action<int> OnNewRequestCountChanged;
        public event Action OnRequestsChanged;

        public void SetNewRequestCount(int count)
        {
            NewRequestCount = Mathf.Max(0, count);
            OnNewRequestCountChanged?.Invoke(NewRequestCount);
        }

        public void MarkAsViewed()
        {
            SetNewRequestCount(0);
        }

        public Task<List<FriendRequestDto>> RefreshAsync() => RefreshRequestsAsync();

        public void AddRealtime(FriendRequestDto request)
        {
            if (request != null)
            {
                _requests.Add(request);
                SetNewRequestCount(NewRequestCount + 1);
                OnRequestsChanged?.Invoke();
            }
        }

        public async Task<List<FriendRequestDto>> RefreshRequestsAsync()
        {
            var list = await FriendClient.GetFriendRequestsAsync();
            _requests.Clear();
            if (list != null)
            {
                _requests.AddRange(list);
                SetNewRequestCount(_requests.Count);
            }
            OnRequestsChanged?.Invoke();
            return _requests;
        }

        public async Task<bool> AcceptAsync(string requestId)
        {
            if (string.IsNullOrEmpty(requestId)) return false;
            bool ok = await FriendClient.AcceptFriendRequestAsync(requestId);
            if (ok)
            {
                _requests.RemoveAll(x => x.RequestId == requestId);
                SetNewRequestCount(Mathf.Max(0, NewRequestCount - 1));
            }
            return ok;
        }

        public async Task<bool> RejectAsync(string requestId)
        {
            if (string.IsNullOrEmpty(requestId)) return false;
            bool ok = await FriendClient.RejectFriendRequestAsync(requestId);
            if (ok)
            {
                _requests.RemoveAll(x => x.RequestId == requestId);
                SetNewRequestCount(Mathf.Max(0, NewRequestCount - 1));
            }
            return ok;
        }

        public async Task<bool> SendAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return false;
            return await FriendClient.SendFriendRequestAsync(userId);
        }

        public async Task<bool> RemoveFriendAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return false;
            return await FriendClient.RemoveFriendAsync(userId);
        }

        public void Clear()
        {
            _requests.Clear();
            SetNewRequestCount(0);
        }
    }
}
