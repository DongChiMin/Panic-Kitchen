using System.Threading.Tasks;
using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Runtime
{
    public class AutoLoginController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent loginPanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;

        private async void Start()
        {
            Debug.Log("[AutoLoginController] Start initialized.");
            UserSession.LoadSessionFromDisk();
            Debug.Log($"[AutoLoginController] Session check: IsLoggedIn={UserSession.IsLoggedIn}, loginPanelEvent is {(loginPanelEvent != null ? "Assigned" : "NULL")}");

            if (UserSession.IsLoggedIn)
            {
                try
                {
                    Debug.Log("[AutoLoginController] Attempting backend token verification...");
                    var accountTask = AccountClient.GetAccountAsync();
                    var profileTask = ProfileClient.GetProfileAsync();

                    await Task.WhenAll(accountTask, profileTask);

                    var account = accountTask.Result;
                    var profile = profileTask.Result;

                    if (account != null && profile != null)
                    {
                        Debug.Log($"[AutoLoginController] Verified successfully for user: {profile.FullName}. Opening MainMenu.");
                        UserSession.CreateSession(
                            UserSession.AccessToken,
                            UserSession.RefreshToken,
                            account.Id,
                            profile.FullName,
                            account.Email,
                            profile.AvatarUrl
                        );

                        menuPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
                        return;
                    }

                    Debug.Log("[AutoLoginController] Account/Profile null, trying token refresh...");
                    bool refreshed = await UserSession.TryRefreshAsync();
                    if (refreshed)
                    {
                        Debug.Log("[AutoLoginController] Refresh succeeded. Opening MainMenu.");
                        menuPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
                        return;
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[AutoLoginController] Backend verification failed: {ex.Message}. Falling back to Login screen.");
                }

                UserSession.ClearSession();
            }

            Debug.Log("[AutoLoginController] Raising loginPanelEvent Open command.");
            loginPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }
    }
}
