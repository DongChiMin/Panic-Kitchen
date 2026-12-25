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

        // ─── Bạn mới (lời mời mình gửi đã được chấp nhận) chưa xem ─────────
        // Realtime: AddNewFriend từ sự kiện FriendRequestAccepted. Lúc offline: SyncNewFriendsAsync so danh sách bạn
        // với tập "bạn đã biết" lưu PlayerPrefs. Xem tab Friend List => MarkFriendsViewed.
        private readonly HashSet<string> _newFriendIds = new();
        public bool HasNewFriends => _newFriendIds.Count > 0;
        public bool IsNewFriend(string userId) => !string.IsNullOrEmpty(userId) && _newFriendIds.Contains(userId);
        public event Action OnNewFriendsChanged;

        public void AddNewFriend(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return;
            _sentTo.Remove(userId);
            if (_newFriendIds.Add(userId))
            {
                PanicKitchen.Feel.UiSfxEvents.Play(PanicKitchen.Feel.UiSfx.FriendAccepted);
                OnNewFriendsChanged?.Invoke();
            }
            // Làm mới các danh sách đang mở (tab Add Friend bỏ "Pending", Friend List thêm bạn mới).
            NotifyChanged();
        }

        /// <summary>Người nhận đã từ chối lời mời mình gửi: bỏ Pending, nút + hiện lại.</summary>
        public void HandleRequestRejected(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return;
            _sentTo.Remove(userId);
            NotifyChanged();
        }

        /// <summary>Người gửi đã hủy lời mời: gỡ khỏi danh sách Request của mình.</summary>
        public void HandleRequestCancelled(string requestId, string senderId)
        {
            int index = _requests.FindIndex(item =>
                (!string.IsNullOrEmpty(requestId) && item.RequestId == requestId) ||
                (string.IsNullOrEmpty(requestId) && item.UserId == senderId && IsPending(item)));
            if (index < 0) return;
            if (IsPending(_requests[index]) && _newRequestCount > 0) _newRequestCount--;
            _requests.RemoveAt(index);
            NotifyChanged();
        }

        /// <summary>Bị xóa bạn: làm mới Friend List / Add Friend, bỏ dấu "bạn mới" nếu có.</summary>
        public void HandleFriendRemoved(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return;
            _sentTo.Remove(userId);
            bool hadNew = _newFriendIds.Remove(userId);
            var known = LoadKnownFriends();
            if (known.Remove(userId)) SaveKnownFriends(known);
            NotifyChanged();
            if (hadNew) OnNewFriendsChanged?.Invoke();
        }

        public async Task SyncNewFriendsAsync()
        {
            var friends = await FriendClient.GetFriendsAsync();
            if (friends == null) return;
            string key = GetKnownFriendsKey();
            bool firstTime = !PlayerPrefs.HasKey(key);
            // Lỗi mạng trả danh sách rỗng: đừng chốt "tập bạn đã biết" rỗng, sẽ khiến mọi bạn sau này bị coi là bạn mới.
            if (firstTime && friends.Count == 0) return;
            var known = LoadKnownFriends();
            bool changed = false;
            foreach (var friend in friends)
            {
                if (friend == null || string.IsNullOrEmpty(friend.UserId)) continue;
                if (firstTime) known.Add(friend.UserId);
                else if (!known.Contains(friend.UserId) && _newFriendIds.Add(friend.UserId)) changed = true;
            }
            if (firstTime) SaveKnownFriends(known);
            if (changed) OnNewFriendsChanged?.Invoke();
        }

        public void MarkFriendsViewed()
        {
            if (_newFriendIds.Count == 0) return;
            var known = LoadKnownFriends();
            known.UnionWith(_newFriendIds);
            SaveKnownFriends(known);
            _newFriendIds.Clear();
            OnNewFriendsChanged?.Invoke();
        }

        private static string GetKnownFriendsKey() => $"FR_KnownFriends_{UserSession.UserId ?? "default"}";

        private static HashSet<string> LoadKnownFriends()
        {
            string raw = PlayerPrefs.GetString(GetKnownFriendsKey(), string.Empty);
            return new HashSet<string>(raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private static void SaveKnownFriends(HashSet<string> known)
        {
            PlayerPrefs.SetString(GetKnownFriendsKey(), string.Join(",", known));
            PlayerPrefs.Save();
        }

        // Mình tự chấp nhận lời mời của người khác: không tính là "bạn mới" ở lần đồng bộ sau.
        private static void RememberKnownFriend(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return;
            var known = LoadKnownFriends();
            if (known.Add(userId)) SaveKnownFriends(known);
        }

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
            if (requests == null) return; // lỗi mạng: giữ danh sách hiện có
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
            if (success)
            {
                PanicKitchen.Feel.UiSfxEvents.Play(PanicKitchen.Feel.UiSfx.FriendAccepted);
                RememberKnownFriend(_requests.Find(item => item.RequestId == requestId)?.UserId);
                UpdateRequestStatus(requestId, "Accepted");
            }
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

        public async Task<FriendSendResult> SendAsync(string targetUserId)
        {
            var result = await FriendClient.SendFriendRequestAsync(targetUserId);
            if (string.IsNullOrEmpty(targetUserId)) return result;
            if (result == FriendSendResult.Sent) _sentTo.Add(targetUserId);
            else if (result == FriendSendResult.BecameFriends)
            {
                // Người kia đã gửi trước => server tự chấp nhận: thành bạn ngay, không phải "bạn mới" cần báo.
                _sentTo.Remove(targetUserId);
                RememberKnownFriend(targetUserId);
                NotifyChanged();
            }
            return result;
        }

        public async Task<bool> CancelAsync(string targetUserId)
        {
            bool success = await FriendClient.CancelFriendRequestAsync(targetUserId);
            if (success && !string.IsNullOrEmpty(targetUserId)) _sentTo.Remove(targetUserId);
            return success;
        }

        /// <summary>Server chỉ báo realtime cho người BỊ xóa, nên phía chủ động xóa phải tự làm mới các danh sách đang mở.</summary>
        public async Task<bool> RemoveFriendAsync(string targetUserId)
        {
            bool success = await FriendClient.RemoveFriendAsync(targetUserId);
            if (success && this != null) HandleFriendRemoved(targetUserId);
            return success;
        }

        public void Clear()
        {
            _sentTo.Clear();
            _resolvedThisView.Clear();
            _requests.Clear();
            _newRequestCount = 0;
            bool hadNewFriends = _newFriendIds.Count > 0;
            _newFriendIds.Clear();
            NotifyChanged();
            if (hadNewFriends) OnNewFriendsChanged?.Invoke();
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
