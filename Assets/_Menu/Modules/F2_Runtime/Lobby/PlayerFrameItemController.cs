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
                view.PlayerButton.onClick.AddListener(OnAvatarClicked);
            if (view != null && view.InfoButton != null)
                view.InfoButton.onClick.AddListener(OpenProfile);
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
                view.PlayerButton.onClick.RemoveListener(OnAvatarClicked);
            if (view != null && view.InfoButton != null)
                view.InfoButton.onClick.RemoveListener(OpenProfile);
            if (view != null && view.KickButton != null)
                view.KickButton.onClick.RemoveListener(KickRequest);
            if (view != null)
                view.AvatarRequested -= LoadAvatar;
        }

        private void LoadAvatar(string avatarUrl)
        {
            int request = ++avatarRequest;
            if (view != null) AvatarCache.RememberUser(view.UserId, avatarUrl);
            // Đã tải trước đó (danh sách lobby cập nhật liên tục, panel mở lại): gán ngay, không tải lại.
            if (AvatarCache.TryGet(avatarUrl, out Sprite cached)) { view?.SetAvatar(cached); return; }
            _ = LoadAvatarAsync(avatarUrl, request);
        }

        private async Task LoadAvatarAsync(string avatarUrl, int request)
        {
            Sprite sprite = await AvatarCache.GetAsync(avatarUrl);
            if (sprite == null || request != avatarRequest || this == null) return;
            view?.SetAvatar(sprite);
        }

        // Host bấm người khác => menu Info/Kick; còn lại mở thẳng profile.
        private void OnAvatarClicked()
        {
            if (view != null && view.CanKick) view.ToggleMenu();
            else OpenProfile();
        }

        private void OpenProfile()
        {
            view?.CloseMenu();
            if (view == null || string.IsNullOrEmpty(view.UserId) || profilePanelEvent == null) return;
            profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open, targetUserId: view.UserId));
        }

        private void KickRequest()
        {
            if (view == null || string.IsNullOrEmpty(view.UserId)) return;
            view.CloseMenu();
            DongChiMin.Shared.ConfirmData.Ask("KICK PLAYER", $"Kick {view.PlayerName} from the lobby?", KickConfirmed, "KICK");
        }

        private async void KickConfirmed()
        {
            if (view == null || string.IsNullOrEmpty(view.UserId)) return;
            if (LobbyData.Instance == null || !LobbyData.Instance.IsHost) return;

            string lobbyCode = LobbyData.Instance.LobbyCode;
            string userId = view.UserId; // slot có thể đã đổi người trong lúc chờ backend
            if (string.IsNullOrEmpty(lobbyCode) || userId == UserSession.UserId) return;

            if (view.KickButton != null) view.KickButton.interactable = false;
            try
            {
                await LobbyApiClient.KickPlayerAsync(lobbyCode, userId);
                LobbyNetworkManager.Instance?.RemoveKickedPlayer(userId);
            }
            catch (LobbyApiException ex)
            {
                Debug.LogWarning($"[PlayerFrameItemController] Kick failed: {ex.Message}");
                LobbyNetworkManager.Instance?.PruneDisconnectedPlayers();
                DongChiMin.Shared.ToastData.Error("Couldn't kick that player. Please try again.");
            }
            finally
            {
                if (view != null && view.KickButton != null)
                    view.KickButton.interactable = true;
            }
        }
    }
}
