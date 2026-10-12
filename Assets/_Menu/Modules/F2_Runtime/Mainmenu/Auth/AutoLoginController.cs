using System.Threading.Tasks;
using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Runtime
{
    public class AutoLoginController : MonoBehaviour
    {
        [SerializeField] private PanelController panelController;

        private async void Start()
        {
            if (panelController == null)
            {
                Debug.LogError("[AutoLoginController] PanelController is missing!");
                return;
            }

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

                    panelController.SetOnMenu(MenuEnum.Main);
                    return;
                }

                bool refreshed = await UserSession.TryRefreshAsync();
                if (refreshed)
                {
                    panelController.SetOnMenu(MenuEnum.Main);
                    return;
                }

                UserSession.ClearSession();
            }

            panelController.SetOnMenu(MenuEnum.Auth);
        }
    }
}
