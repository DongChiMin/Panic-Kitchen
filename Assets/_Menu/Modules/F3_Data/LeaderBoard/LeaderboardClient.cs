using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Menu.Data
{
    public static class LeaderboardClient
    {
        public static async Task<TopPlayerDTO> GetMyRankAsync()
        {
            try
            {
                return await ApiHttpClient.SendJsonAsync<TopPlayerDTO>(() => UnityWebRequest.Get(ApiConfig.Leaderboard.MyRank));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LeaderboardClient] GetMyRank failed: {ex.Message}");
                return null;
            }
        }

        public static async Task<List<TopPlayerDTO>> GetTopPlayersAsync(int count)
        {
            if (count <= 0) return new List<TopPlayerDTO>();
            try
            {
                var raw = await ApiHttpClient.SendAsync(() => UnityWebRequest.Get(ApiConfig.Leaderboard.Top(count)));
                return JsonUtility.FromJson<TopPlayerListDTO>($"{{\"Players\":{raw}}}")?.Players ?? new List<TopPlayerDTO>();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LeaderboardClient] GetTopPlayers failed: {ex.Message}");
                return null;
            }
        }
    }
}
