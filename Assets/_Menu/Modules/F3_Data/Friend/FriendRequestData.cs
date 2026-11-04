using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    public class FriendRequestData : Singleton<FriendRequestData>
    {
        private static bool _isApplicationQuitting;
        private readonly List<FriendRequestDto> _requests = new();
        private int _newRequestCount;
        private readonly HashSet<string> _sentTo = new();
        private readonly HashSet<string> _resolvedThisView = new();

        public IReadOnlyList<FriendRequestDto> Requests => _requests;
        public int NewRequestCount => _newRequestCount;
        public event Action OnRequestsChanged;
        public event Action<int> OnNewRequestCountChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => _isApplicationQuitting = false;

        private void OnApplicationQuit() => _isApplicationQuitting = true;

        protected override void Awake()
        {
            base.Awake();
            if (Singleton<FriendRequestData>.Instance == this)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
                MenuRealtimeData.EnsureInstance();
            }
        }

        public static FriendRequestData EnsureInstance()
        {
            if (_isApplicationQuitting) return null;
            if (Singleton<FriendRequestData>.Instance != null) return Singleton<FriendRequestData>.Instance;
            var existing = FindAnyObjectByType<FriendRequestData>(FindObjectsInactive.Include);
            if (existing != null) return existing;
            if (!Application.isPlaying) return null;
            return new GameObject(nameof(FriendRequestData)).AddComponent<FriendRequestData>();
        }

        public new static FriendRequestData Instance => EnsureInstance();

        public async Task RefreshAsync()
        {
            var requests = await FriendClient.GetFriendRequestsAsync();
            _requests.Clear();
            _newRequestCount = 0;

            DateTime lastViewed = GetLastViewedTime();
            foreach (var request in requests)
            {
                if (request == null) continue;
                request.Normalize();
                _requests.Add(request);
                if (IsPending(request) && IsNewerThanLastViewed(request, lastViewed)) _newRequestCount++;
            }

            NotifyChanged();
        }

        public void AddRealtime(FriendRequestDto request)
        {
            if (request == null) return;
            request.Normalize();
            if (string.IsNullOrEmpty(request.RequestId)) return;

            int index = _requests.FindIndex(item => item.RequestId == request.RequestId);
            if (index >= 0) _requests[index] = request;
            else
            {
                _requests.Insert(0, request);
                if (IsPending(request)) _newRequestCount++;
            }
            NotifyChanged();
        }

        public void MarkAsViewed()
        {
            if (_newRequestCount == 0) return;
            PlayerPrefs.SetString(GetLastViewedKey(), DateTime.UtcNow.ToString("o"));
            PlayerPrefs.Save();
            _newRequestCount = 0;
            OnNewRequestCountChanged?.Invoke(_newRequestCount);
        }

        public async Task<bool> AcceptAsync(string requestId)
        {
            bool success = await FriendClient.AcceptFriendRequestAsync(requestId);
            if (success) UpdateRequestStatus(requestId, "Accepted");
            return success;
        }

        public async Task<bool> RejectAsync(string requestId)
        {
            bool success = await FriendClient.RejectFriendRequestAsync(requestId);
            if (success) UpdateRequestStatus(requestId, "Rejected");
            return success;
        }

        /// <summary>Đã gửi lời mời tới user này trong phiên hiện tại (server chưa trả RequestSent vẫn hiển thị đúng).</summary>
        public bool IsRequestSent(string userId) => !string.IsNullOrEmpty(userId) && _sentTo.Contains(userId);

        /// <summary>Request đã Accept/Reject khi đang mở panel — vẫn hiện trong tab Request cho tới khi đóng panel.</summary>
        public bool IsResolvedThisView(string requestId) => !string.IsNullOrEmpty(requestId) && _resolvedThisView.Contains(requestId);

        public void ClearResolvedThisView() => _resolvedThisView.Clear();

        /// <summary>Đồng bộ trạng thái "đã gửi" theo dữ liệu server (vd. bị từ chối => quay lại Stranger => nút +).</summary>
        public void SyncSentState(string userId, string relationship)
        {
            if (string.IsNullOrEmpty(userId)) return;
            if (string.Equals(relationship, FriendRelationshipNames.RequestSent, StringComparison.OrdinalIgnoreCase)) _sentTo.Add(userId);
            else _sentTo.Remove(userId);
        }

        public async Task<bool> SendAsync(string targetUserId)
        {
            bool success = await FriendClient.SendFriendRequestAsync(targetUserId);
            if (success && !string.IsNullOrEmpty(targetUserId)) _sentTo.Add(targetUserId);
            return success;
        }

        public async Task<bool> CancelAsync(string targetUserId)
        {
            bool success = await FriendClient.CancelFriendRequestAsync(targetUserId);
            if (success && !string.IsNullOrEmpty(targetUserId)) _sentTo.Remove(targetUserId);
            return success;
        }

        public Task<bool> RemoveFriendAsync(string targetUserId) => FriendClient.RemoveFriendAsync(targetUserId);

        public void Clear()
        {
            _sentTo.Clear();
            _resolvedThisView.Clear();
            _requests.Clear();
            _newRequestCount = 0;
            NotifyChanged();
        }

        private void UpdateRequestStatus(string requestId, string status)
        {
            var request = _requests.Find(item => item.RequestId == requestId);
            if (request == null) return;
            _resolvedThisView.Add(requestId);
            bool wasPending = IsPending(request);
            request.RequestStatus = status;
            if (wasPending && _newRequestCount > 0) _newRequestCount--;
            NotifyChanged();
        }

        private void NotifyChanged()
        {
            OnRequestsChanged?.Invoke();
            OnNewRequestCountChanged?.Invoke(_newRequestCount);
        }

        private static bool IsPending(FriendRequestDto request) =>
            string.Equals(request.RequestStatus, "Pending", StringComparison.OrdinalIgnoreCase);

        private static bool IsNewerThanLastViewed(FriendRequestDto request, DateTime lastViewed) =>
            DateTime.TryParse(request.CreateAt, null, DateTimeStyles.RoundtripKind, out DateTime createdAt) && createdAt > lastViewed;

        private static string GetLastViewedKey() => $"FR_LastViewed_{UserSession.UserId ?? "default"}";

        private static DateTime GetLastViewedTime()
        {
            return DateTime.TryParse(PlayerPrefs.GetString(GetLastViewedKey(), string.Empty), null,
                DateTimeStyles.RoundtripKind, out DateTime result)
                ? result
                : DateTime.MinValue;
        }
    }
}
