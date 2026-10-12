using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Menu.Data
{
    [Serializable]
    public class AccountResponseDto
    {
        public string Id;
        public string Email;
        public bool HasPassword;
        public bool IsGoogleAccount;
    }

    public static class AccountClient
    {
        private static void SetAuthHeader(UnityWebRequest request)
        {
            string token = UserSession.AccessToken;
            if (!string.IsNullOrEmpty(token))
                request.SetRequestHeader("Authorization", $"Bearer {token}");
        }

        public static async Task<AccountResponseDto> GetAccountAsync()
        {
            using var request = UnityWebRequest.Get(ApiConfig.Account.Base);
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
                return JsonUtility.FromJson<AccountResponseDto>(request.downloadHandler.text);

            if (request.responseCode == 401)
            {
                bool refreshed = await UserSession.TryRefreshAsync();
                if (refreshed) return await GetAccountAsync();
            }

            Debug.LogError($"[AccountClient] GetAccount Error: {request.error} - {request.downloadHandler.text}");
            return null;
        }

        public static async Task<bool> DeleteAccountAsync()
        {
            using var request = UnityWebRequest.Delete(ApiConfig.Account.Base);
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
                return true;

            Debug.LogError($"[AccountClient] DeleteAccount Error: {request.error} - {request.downloadHandler.text}");
            return false;
        }
    }
}
