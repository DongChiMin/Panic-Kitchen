using System.Threading.Tasks;
using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.UI;

namespace PanicKitchen.Menu.Runtime
{
    public class AutoLoginController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent loginPanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;

        private async void Start()
        {
            // The live lobby will open its own panel when returning from a match.
            if (LobbyManager.HasActiveLobbySession())
            {
                IntroController.NotifyMenuReady();
                return;
            }

            Debug.Log("[AutoLoginController] Start initialized.");
            UserSession.LoadSessionFromDisk();
            Debug.Log($"[AutoLoginController] Session check: IsLoggedIn={UserSession.IsLoggedIn}, loginPanelEvent is {(loginPanelEvent != null ? "Assigned" : "NULL")}");

            if (UserSession.IsLoggedIn)
            {
                // Không còn màn "Checking session…": intro giữ màn đen + spinner cho tới khi menu sẵn sàng.
                try
                {
                    Debug.Log("[AutoLoginController] Attempting backend token verification...");
                    var accountTask = AccountClient.GetAccountAsync();
                    var profileTask = ProfileClient.GetProfileAsync();

                    await Task.WhenAll(accountTask, profileTask);
                    if (this == null) return; // Stop giữa lúc xác thực (Domain Reload tắt nên await vẫn chạy tiếp ở phiên sau)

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

                        OpenEntryPanel();
                        return;
                    }

                    Debug.Log("[AutoLoginController] Account/Profile null, trying token refresh...");
                    bool refreshed = await UserSession.TryRefreshAsync();
                    if (this == null) return;
                    if (refreshed)
                    {
                        Debug.Log("[AutoLoginController] Refresh succeeded. Opening MainMenu.");
                        OpenEntryPanel();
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
            GameplayLoadingScreen.FinishMenuLoading();
            IntroController.NotifyMenuReady();
        }

        /// <summary>
        /// Mở panel đầu tiên sau khi MainMenu_Scene load xong.
        ///
        /// Khi quay về từ Gameplay (Return to Room ở Level Summary) thì phiên lobby vẫn còn sống:
        /// đích đến phải là lobby ghép trận, và panel đó đã được LobbyNetworkManager mở lại lúc
        /// scene load xong. Mở thêm menu chính ở đây sẽ chồng lên trên lobby → người chơi thấy
        /// mình bị trả về menu dù vẫn đang trong phòng.
        /// </summary>
        private void OpenEntryPanel()
        {
            if (LobbyManager.HasActiveLobbySession())
            {
                Debug.Log("[AutoLoginController] Phiên lobby còn sống — giữ nguyên lobby, không mở menu chính.");
                IntroController.NotifyMenuReady();
                return;
            }

            menuPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
            GameplayLoadingScreen.FinishMenuLoading();
            IntroController.NotifyMenuReady();
        }
    }
}
