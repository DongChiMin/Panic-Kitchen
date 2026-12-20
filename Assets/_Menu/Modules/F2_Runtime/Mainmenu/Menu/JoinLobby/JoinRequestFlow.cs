using System;
using System.Threading.Tasks;
using DongChiMin.Shared;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>
    /// Người chơi không vào thẳng phòng nữa: gửi yêu cầu cho host, host đồng ý thì mới join.
    /// Dùng cho nhập mã phòng và nút Join ở danh sách bạn bè.
    /// </summary>
    public static class JoinRequestFlow
    {
        private static TaskCompletionSource<JoinRequestResultDto> _waiting;

        public static bool IsWaiting => _waiting != null;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _waiting = null;

        /// <param name="onComplete">(true, null) khi đã vào phòng; (false, lý do) khi bị từ chối/hết thời gian/lỗi.</param>
        public static async Task RequestAsync(string lobbyCode, Action<bool, string> onComplete, Action onWaitingForHost = null)
        {
            if (IsWaiting)
            {
                onComplete?.Invoke(false, "You already have a join request waiting for a host.");
                return;
            }

            var realtime = MenuRealtimeData.Instance;
            var hub = realtime?.HubClient;
            if (hub == null)
            {
                onComplete?.Invoke(false, "You're offline. Check your connection and try again.");
                return;
            }

            // Domain Reload tắt: nếu bấm Stop giữa lúc chờ host, phần sau của hàm vẫn chạy ở phiên Play kế tiếp → phải tự dừng.
            int session = PlaySession.Id;
            LobbyInviteDto request;
            try { request = await hub.RequestJoinLobbyAsync(lobbyCode); }
            catch (InvalidOperationException exception)
            {
                if (PlaySession.IsStale(session)) return;
                onComplete?.Invoke(false, exception.Message);
                return;
            }
            if (PlaySession.IsStale(session)) return;

            var source = new TaskCompletionSource<JoinRequestResultDto>();
            _waiting = source;
            void OnResolved(JoinRequestResultDto result)
            {
                if (result != null && result.RequestId == request.InviteId) source.TrySetResult(result);
            }

            realtime.OnJoinRequestResolved += OnResolved;
            onWaitingForHost?.Invoke();
            ToastData.Show("Request sent. Waiting for the host to accept...");

            float waitSeconds = (request.LifetimeSeconds > 0 ? request.LifetimeSeconds : 15) + 2f;
            var finished = await Task.WhenAny(source.Task, Task.Delay(TimeSpan.FromSeconds(waitSeconds)));

            if (realtime != null) realtime.OnJoinRequestResolved -= OnResolved;
            if (PlaySession.IsStale(session)) return; // _waiting đã được reset ở đầu phiên mới
            _waiting = null;

            if (finished != source.Task)
            {
                await hub.CancelJoinRequestAsync(request.InviteId);
                if (PlaySession.IsStale(session)) return;
                onComplete?.Invoke(false, "The host didn't respond. Try again in a moment.");
                return;
            }

            var answer = source.Task.Result;
            if (!answer.Accepted)
            {
                onComplete?.Invoke(false, string.IsNullOrEmpty(answer.Message) ? "The host declined your request." : answer.Message);
                return;
            }

            ToastData.Success("Request accepted! Joining the room...");
            await LobbyManager.SwitchLobbyAsync(lobbyCode, onComplete);
        }
    }
}
