using System;
using UnityEngine;
using DongChiMin.Shared;

namespace PanicKitchen.Menu.Core
{
    public enum MenuPanelAction
    {
        Open,
        Close
    }

    public struct MenuPanelCommand
    {
        public MenuPanelAction Action;
        public Action OnComplete;
        public string TargetUserId;

        public MenuPanelAction action => Action;
        public Action onComplete => OnComplete;
        public string targetUserId => TargetUserId;

        public MenuPanelCommand(MenuPanelAction action, Action onComplete = null, string targetUserId = null)
        {
            Action = action;
            OnComplete = onComplete;
            TargetUserId = targetUserId;
        }
    }

    [CreateAssetMenu(fileName = "MenuPanelEvent", menuName = "Events/UI/MenuPanelEvent")]
    public class MenuPanelEvent : GameEvent<MenuPanelCommand>
    {
    }
}
