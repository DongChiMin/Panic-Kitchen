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
            UserSession.LoadSessionFromDisk();

            if (UserSession.IsLoggedIn)
            {
                var accountTask = AccountClient.GetAccountAsync();
                var profileTask = ProfileClient.GetProfileAsync();

                await Task.WhenAll(accountTask, profileTask);

                var account = accountTask.Result;
                var profile = profileTask.Result;

                if (account != null && profile != null)
                {
                    UserSession.CreateSession(
                        UserSession.AccessToken,
                        UserSession.RefreshToken,
                        account.Id,
                        profile.FullName,
                        account.Email,
                        profile.AvatarUrl
                    );

                    menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
                    return;
                }

                bool refreshed = await UserSession.TryRefreshAsync();
                if (refreshed)
                {
                    menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
                    return;
                }

                UserSession.ClearSession();
            }

            loginPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }
    }
}
