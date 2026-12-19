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
        public string ResultId;
        public string StageId;
        public int Score;
        public int PlayerCount;
    }

    [Serializable]
    public class GameResultResponseDto
    {
        public string message;
        public int starCollected;
        public int totalPlayed;
        public int totalStars;
        public int maxStage;
    }

    public static class GameResultClient
    {
        // POST /api/game/result — lỗi thì ném ra để PendingGameResults quyết định giữ hay bỏ.
        public static async Task<GameResultResponseDto> SubmitAsync(GameResultRequestDto request)
        {
            string json = JsonUtility.ToJson(request);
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
    }
}
