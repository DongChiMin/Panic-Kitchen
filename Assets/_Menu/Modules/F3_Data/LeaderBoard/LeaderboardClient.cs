using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Data
{

    public static class LeaderboardClient
    {
        public static async Task<List<TopPlayerDTO>> GetTopPlayersAsync(int count)
        {
            if (count <= 0) return new List<TopPlayerDTO>();
            try
            {
                using var request = UnityWebRequest.Get(ApiConfig.Leaderboard.Top(count));
                string token = UserSession.AccessToken;
                if (!string.IsNullOrEmpty(token))
                    request.SetRequestHeader("Authorization", $"Bearer {token}");

                var op = request.SendWebRequest();
                while (!op.isDone) await Task.Yield();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    var raw = request.downloadHandler.text;
                    return JsonUtility.FromJson<TopPlayerListDTO>($"{{\"Players\":{raw}}}")?.Players ?? new List<TopPlayerDTO>();
                }
                return new List<TopPlayerDTO>();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LeaderboardClient] GetTopPlayers failed: {ex.Message}");
                return new List<TopPlayerDTO>();
            }
        }
    }
}
