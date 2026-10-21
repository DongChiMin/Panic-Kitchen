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
        public static async Task<AccountResponseDto> GetAccountAsync()
        {
            try
            {
                return await ApiHttpClient.SendJsonAsync<AccountResponseDto>(() => UnityWebRequest.Get(ApiConfig.Account.Base));
            }
            catch (Exception ex) { Debug.LogError($"[AccountClient] GetAccount failed: {ex.Message}"); }
            return null;
        }

        public static async Task<bool> DeleteAccountAsync()
        {
            try
            {
                await ApiHttpClient.SendAsync(() => UnityWebRequest.Delete(ApiConfig.Account.Base));
                return true;
            }
            catch (Exception ex) { Debug.LogError($"[AccountClient] DeleteAccount failed: {ex.Message}"); return false; }
        }
    }
}
