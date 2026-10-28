using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class FriendPanelController : MonoBehaviour
    {
        [SerializeField] private FriendPanelView view;
        [SerializeField] private FriendWidgetController widget;
        [SerializeField] private MenuPanelEvent panelEvent;

        private void Awake()
        {
            if (view == null) view = GetComponent<FriendPanelView>();
            if (widget == null) widget = GetComponentInChildren<FriendWidgetController>(true);
        }

        public void ChangeTab(FriendWidgetMode mode)
        {
            view?.Select(mode);
            widget?.SetMode(mode);
        }

        public void ResetToDefault() => ChangeTab(FriendWidgetMode.FriendList);
        public void Exit() => panelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Close));
        public void Close(System.Action onComplete) =>
            panelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: onComplete));
    }
}
