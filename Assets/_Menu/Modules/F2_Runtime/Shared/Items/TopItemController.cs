using System;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    [RequireComponent(typeof(TopItemView))]
    public class TopItemController : MonoBehaviour
    {
        [SerializeField] private TopItemView view;
        [SerializeField] private MenuPanelEvent profilePanelEvent;

        public TopItemView View => view;
        public event Action<TopItemView> OnInfoClicked;

        private void Awake()
        {
            if (view == null) view = GetComponent<TopItemView>();
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<TopItemView>();
            if (view != null && view.BTN_info != null)
                view.BTN_info.onClick.AddListener(HandleInfoClick);
        }

        private void OnDisable()
        {
            if (view != null && view.BTN_info != null)
                view.BTN_info.onClick.RemoveListener(HandleInfoClick);
        }

        public void Setup(TopPlayerDTO data)
        {
            if (view == null) view = GetComponent<TopItemView>();
            if (view != null) view.Bind(data);
        }

        private void HandleInfoClick()
        {
            if (view == null || view.Data == null ||
                string.IsNullOrEmpty(view.Data.UserId) || profilePanelEvent == null)
                return;

            profilePanelEvent.Raise(new MenuPanelCommand(
                MenuPanelAction.Open, targetUserId: view.Data.UserId));
            OnInfoClicked?.Invoke(view);
        }
    }
}
