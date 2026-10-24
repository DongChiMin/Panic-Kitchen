using System.Threading.Tasks;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class PlayerFrameItemController : MonoBehaviour
    {
        [SerializeField] private PlayerFrameItemView view;
        [SerializeField] private MenuPanelEvent profilePanelEvent;

        private int avatarRequest;

        private void Awake()
        {
            if (view == null) view = GetComponent<PlayerFrameItemView>();
        }

        private void OnEnable()
        {
            if (view != null && view.PlayerButton != null)
                view.PlayerButton.onClick.AddListener(OpenProfile);
            if (view != null && view.KickButton != null)
                view.KickButton.onClick.AddListener(KickRequest);
            if (view != null)
            {
                view.AvatarRequested += LoadAvatar;
                if (!string.IsNullOrEmpty(view.AvatarUrl))
                    LoadAvatar(view.AvatarUrl);
            }
        }

        private void OnDisable()
        {
            avatarRequest++;
            if (view != null && view.PlayerButton != null)
                view.PlayerButton.onClick.RemoveListener(OpenProfile);
            if (view != null && view.KickButton != null)
                view.KickButton.onClick.RemoveListener(KickRequest);
            if (view != null)
                view.AvatarRequested -= LoadAvatar;
        }

        private void LoadAvatar(string avatarUrl)
        {
            int request = ++avatarRequest;
            _ = LoadAvatarAsync(avatarUrl, request);
        }

        private async Task LoadAvatarAsync(string avatarUrl, int request)
        {
            Texture2D texture = await ProfileClient.DownloadAvatarAsync(avatarUrl);
            if (texture == null || request != avatarRequest || this == null) return;

            view?.SetAvatar(Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f)));
        }

        private void OpenProfile()
        {
            if (view == null || string.IsNullOrEmpty(view.UserId) || profilePanelEvent == null) return;
            profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open, targetUserId: view.UserId));
        }

        private async void KickRequest()
        {
            if (view == null || string.IsNullOrEmpty(view.UserId)) return;
            if (LobbyData.Instance == null || !LobbyData.Instance.IsHost) return;

            string lobbyCode = LobbyData.Instance.LobbyCode;
            if (string.IsNullOrEmpty(lobbyCode) || view.UserId == UserSession.UserId) return;

            if (view.KickButton != null) view.KickButton.interactable = false;
            try
            {
                await LobbyApiClient.KickPlayerAsync(lobbyCode, view.UserId);
            }
            catch (LobbyApiException ex)
            {
                Debug.LogWarning($"[PlayerFrameItemController] Kick failed: {ex.Message}");
            }
            finally
            {
                if (view != null && view.KickButton != null)
                    view.KickButton.interactable = true;
            }
        }
    }
}
