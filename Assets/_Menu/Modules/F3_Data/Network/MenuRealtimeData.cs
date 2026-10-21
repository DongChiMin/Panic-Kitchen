using System;
using PanicKitchen.Core;

namespace PanicKitchen.Menu.Data
{
    public class MenuRealtimeData : Singleton<MenuRealtimeData>
    {
        public event Action<string> OnPresenceChanged;

        public void Connect()
        {
        }

        public void ClearOnLogout()
        {
        }

        public void NotifyPresenceChanged(string userId)
        {
            OnPresenceChanged?.Invoke(userId);
        }
    }
}
