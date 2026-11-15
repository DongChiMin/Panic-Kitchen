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
        private ItemAvatarLoader _avatarLoader;

        public TopItemView View => view;
        public event Action<TopItemView> OnAvatarClicked;

        private void Awake()
        {
            if (view == null) view = GetComponent<TopItemView>();
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<TopItemView>();
            if (view != null && view.Btn_Avatar != null)
                view.Btn_Avatar.onClick.AddListener(HandleAvatarClick);
            if (view != null && view.Data != null)
            {
                _avatarLoader ??= new ItemAvatarLoader(view.Btn_Avatar != null ? view.Btn_Avatar.image : null);
                _avatarLoader.Load(view.Data.AvatarUrl, view.Data.UserId);
            }
        }

        private void OnDisable()
        {
            _avatarLoader?.Cancel();
            if (view != null && view.Btn_Avatar != null)
                view.Btn_Avatar.onClick.RemoveListener(HandleAvatarClick);
        }

        public void Setup(TopPlayerDTO data)
        {
            if (view == null) view = GetComponent<TopItemView>();
            if (view != null) view.Bind(data);
            if (view?.Btn_Avatar != null)
            {
                _avatarLoader ??= new ItemAvatarLoader(view.Btn_Avatar.image);
                _avatarLoader.Load(data?.AvatarUrl, data?.UserId);
            }
        }

        private void HandleAvatarClick()
        {
            if (view == null || view.Data == null ||
                string.IsNullOrEmpty(view.Data.UserId) || profilePanelEvent == null)
                return;

            profilePanelEvent.Raise(new MenuPanelCommand(
                MenuPanelAction.Open, targetUserId: view.Data.UserId));
            OnAvatarClicked?.Invoke(view);
        }
    }
}
