using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    /// <summary>
    /// Hàng đợi kết quả ván chưa gửi được lên backend (PlayerPrefs theo UserId): chỉ xoá khi server đã nhận,
    /// nên mất mạng hay tắt game vẫn gửi lại được ở lần tải hồ sơ / kết thúc ván sau.
    /// Server nhận diện theo ResultId nên gửi lại không bị ghi trùng.
    /// </summary>
    public static class PendingGameResults
    {
        private const string KeyPrefix = "PK_PendingResults_";
        private const int MaxItems = 50;

        [Serializable]
        private sealed class Queue
        {
            public List<GameResultRequestDto> items = new List<GameResultRequestDto>();
        }

        private static Task _flush = Task.CompletedTask;

        public static void Enqueue(GameResultRequestDto result)
        {
            Queue queue = Load(result.UserId);
            queue.items.Add(result);
            if (queue.items.Count > MaxItems) queue.items.RemoveRange(0, queue.items.Count - MaxItems);
            Save(result.UserId, queue);
        }

        /// <summary>Gửi các kết quả đang chờ của tài khoản đang đăng nhập. Đang gửi dở thì trả về chính lượt gửi đó.</summary>
        public static Task FlushAsync()
        {
            if (_flush.IsCompleted) _flush = SendAllAsync();
            return _flush;
        }

        private static async Task SendAllAsync()
        {
            var tried = new HashSet<string>();
            while (true)
            {
                string userId = UserSession.UserId;
                if (!UserSession.IsLoggedIn || string.IsNullOrEmpty(userId)) return;

                // Đọc lại mỗi vòng: kết quả mới có thể được thêm trong lúc đang gửi.
                GameResultRequestDto next = Load(userId).items.Find(item => !tried.Contains(item.ResultId));
                if (next == null) return;
                tried.Add(next.ResultId);

                try
                {
                    GameResultResponseDto response = await GameResultClient.SubmitAsync(next);
                    Remove(userId, next.ResultId);
                    if (UserSession.UserId != userId) continue;
                    LevelProgressData.Record(next.StageId, response.starCollected);
                    Debug.Log($"[PendingGameResults] Saved {next.StageId}: {response.starCollected}★ {next.Score} pts → stars {response.totalStars}, maxStage {response.maxStage}");
                }
                catch (ApiRequestException ex) when (ex.StatusCode == 400)
                {
                    Debug.LogWarning($"[PendingGameResults] Server từ chối {next.StageId}, bỏ: {ex.Message}");
                    Remove(userId, next.ResultId);
                }
                catch (ApiRequestException ex) when (ex.StatusCode == 422)
                {
                    // Server chưa có level này trong bảng: giữ lại, gửi tiếp các kết quả khác.
                    Debug.LogWarning($"[PendingGameResults] Chưa gửi được {next.StageId}: {ex.Message}");
                }
                catch (Exception ex)
                {
                    // Mất mạng / server lỗi / phiên hết hạn: dừng, lần sau gửi lại.
                    Debug.LogWarning($"[PendingGameResults] Gửi thất bại, sẽ thử lại: {ex.Message}");
                    return;
                }
            }
        }

        private static Queue Load(string userId)
        {
            string json = PlayerPrefs.GetString(KeyPrefix + userId, string.Empty);
            return string.IsNullOrEmpty(json) ? new Queue() : JsonUtility.FromJson<Queue>(json) ?? new Queue();
        }

        private static void Save(string userId, Queue queue)
        {
            if (queue.items.Count == 0) PlayerPrefs.DeleteKey(KeyPrefix + userId);
            else PlayerPrefs.SetString(KeyPrefix + userId, JsonUtility.ToJson(queue));
            PlayerPrefs.Save();
        }

        private static void Remove(string userId, string resultId)
        {
            Queue queue = Load(userId);
            queue.items.RemoveAll(item => item.ResultId == resultId);
            Save(userId, queue);
        }
    }
}
