using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Menu.Data
{
    [Serializable]
    public class GameResultRequestDto
    {
        public string UserId;
        public string StageId;
        public int Score;
        public int StarCollected;
        public int PlayTime;
        public int StageOrder;
        public int Star1Req;
        public int Star2Req;
        public int Star3Req;
    }

    [Serializable]
    public class GameResultResponseDto
    {
        public string message;
        public int totalPlayed;
        public int totalStars;
        public int maxStage;
    }

    public static class GameResultClient
    {
        // POST /api/game/result — trả null nếu lỗi (đã log).
        public static async Task<GameResultResponseDto> SubmitAsync(GameResultRequestDto request)
        {
            string json = JsonUtility.ToJson(request);
            try
            {
                string raw = await ApiHttpClient.SendAsync(() =>
                {
                    var req = new UnityWebRequest(ApiConfig.Game.Result, "POST")
                    {
                        uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                        downloadHandler = new DownloadHandlerBuffer()
                    };
                    req.SetRequestHeader("Content-Type", "application/json");
                    return req;
                });
                return JsonUtility.FromJson<GameResultResponseDto>(raw);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameResultClient] Submit failed: {ex.Message}");
                return null;
            }
        }
    }
}
