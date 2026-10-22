using DongChiMin.Shared;
using UnityEngine;

namespace PanicKitchen.Menu.Core
{
    public enum MenuPanelAction
    {
        Open,
        Close
    }

    [System.Serializable]
    public struct MenuPanelCommand
    {
        public MenuPanelAction action;
        public string targetUserId;
        public MenuEnum origin;
        [System.NonSerialized] public System.Action onComplete;

        public MenuPanelAction Action => action;
        public System.Action OnComplete => onComplete;

        public MenuPanelCommand(MenuPanelAction action, string targetUserId = null, MenuEnum origin = MenuEnum.Main,
            System.Action onComplete = null)
        {
            this.action = action;
            this.targetUserId = targetUserId;
            this.origin = origin;
            this.onComplete = onComplete;
        }
    }
    
    [CreateAssetMenu(fileName = "MenuPanelEvent", menuName = "Events/Menu/Panel Event")]
    public sealed class MenuPanelEvent : GameEvent<MenuPanelCommand>{}
}
