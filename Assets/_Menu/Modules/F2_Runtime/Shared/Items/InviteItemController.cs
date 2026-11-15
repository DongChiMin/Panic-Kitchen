using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;

namespace PanicKitchen.Menu.Runtime
{
    [RequireComponent(typeof(InviteItemView))]
    public class InviteItemController : MonoBehaviour
    {
        [SerializeField] private InviteItemView view;
        [SerializeField] private MenuPanelEvent profilePanelEvent;
        private Coroutine _timeLifeRoutine;
        private ItemAvatarLoader _avatarLoader;

        public InviteItemView View => view;

        public event Action<InviteItemView> OnAcceptClicked;
        public event Action<InviteItemView> OnRejectClicked;
        public event Action<InviteItemView> OnAvatarClicked;

        private void Awake()
        {
            if (view == null) view = GetComponent<InviteItemView>();
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<InviteItemView>();
            if (view == null) return;

            if (view.Btn_Accept != null) view.Btn_Accept.onClick.AddListener(HandleAcceptClick);
            if (view.Btn_Reject != null) view.Btn_Reject.onClick.AddListener(HandleRejectClick);
            if (view.Btn_Avatar != null) view.Btn_Avatar.onClick.AddListener(HandleAvatarClick);
            if (view.Data != null) LoadAvatar(view.Data.SenderAvatarUrl, view.Data.SenderId);
            StartLifetimeIfReady();
        }

        private void OnDisable()
        {
            if (_timeLifeRoutine != null)
            {
                StopCoroutine(_timeLifeRoutine);
                _timeLifeRoutine = null;
            }
            _avatarLoader?.Cancel();
            if (view == null) return;

            if (view.Btn_Accept != null) view.Btn_Accept.onClick.RemoveListener(HandleAcceptClick);
            if (view.Btn_Reject != null) view.Btn_Reject.onClick.RemoveListener(HandleRejectClick);
            if (view.Btn_Avatar != null) view.Btn_Avatar.onClick.RemoveListener(HandleAvatarClick);
        }

        public void Setup(LobbyInviteDto data)
        {
            if (view == null) view = GetComponent<InviteItemView>();
            if (view == null) return;
            view.Bind(data);
            LoadAvatar(data?.SenderAvatarUrl, data?.SenderId);
            if (_timeLifeRoutine != null) StopCoroutine(_timeLifeRoutine);
            _timeLifeRoutine = null;
            StartLifetimeIfReady();
        }

        private void StartLifetimeIfReady()
        {
            if (!isActiveAndEnabled || view == null || view.Data == null || _timeLifeRoutine != null)
                return;

            _timeLifeRoutine = StartCoroutine(RunTimeLife());
        }

        private async void HandleAcceptClick()
        {
            if (view == null || view.Data == null) return;

            var invite = view.Data;

            // Yêu cầu xin vào phòng: host đồng ý => người xin vào tự join phía họ.
            if (invite.IsJoinRequest)
            {
                if (view.Btn_Accept != null) view.Btn_Accept.interactable = false;
                if (view.Btn_Reject != null) view.Btn_Reject.interactable = false;
                if (!await LobbyInviteData.Instance.RespondJoinRequestAsync(invite.InviteId, true))
                    DongChiMin.Shared.ToastData.Error("Couldn't answer that request. It may have expired.");
                return;
            }

            Debug.Log($"[InviteItemController] Accept clicked for invite {view.Data.InviteId} to lobby {view.Data.LobbyCode}");
            
            // Disable buttons during processing to prevent duplicate requests
            if (view.Btn_Accept != null) view.Btn_Accept.interactable = false;
            if (view.Btn_Reject != null) view.Btn_Reject.interactable = false;

            bool success = await LobbyManager.SwitchLobbyAsync(invite.LobbyCode, (ok, errorMessage) =>
            {
                if (ok) return;
                ServerNotificationData.Instance.Add(new ServerNotificationDto
                {
                    Title = ServerNotificationTitle.FailedToJoinLobby,
                    Body = string.IsNullOrEmpty(errorMessage) ? "Unable to join this lobby." : errorMessage
                });
            });

            if (success)
            {
                LobbyInviteData.Instance.Remove(invite.InviteId);
                var hub = MenuRealtimeData.Instance?.HubClient;
                if (hub != null) await hub.DismissLobbyInviteAsync(invite.InviteId);
            }
            else if (view != null)
            {
                view.Bind(view.Data); // bật lại Accept (ẩn nếu phòng đã đầy)
                if (view.Btn_Reject != null) view.Btn_Reject.interactable = true;
            }

            OnAcceptClicked?.Invoke(view);
        }

        private void HandleRejectClick()
        {
            if (view == null || view.Data == null) return;

            if (view.Data.IsJoinRequest) _ = LobbyInviteData.Instance.RespondJoinRequestAsync(view.Data.InviteId, false);
            else _ = LobbyInviteData.Instance.RejectAsync(view.Data.InviteId);
            OnRejectClicked?.Invoke(view);
        }

        private void LoadAvatar(string url, string userId)
        {
            if (view?.Btn_Avatar == null) return;
            _avatarLoader ??= new ItemAvatarLoader(view.Btn_Avatar.image);
            _avatarLoader.Load(url, userId);
        }

        private void HandleAvatarClick()
        {
            if (view?.Data == null || string.IsNullOrEmpty(view.Data.SenderId) || profilePanelEvent == null)
                return;

            profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open,
                targetUserId: view.Data.SenderId));
            OnAvatarClicked?.Invoke(view);
        }

        // Chỉ cập nhật thanh thời gian; việc hết hạn do InviteController xử lý tập trung (kể cả thẻ đang bị ẩn).
        private System.Collections.IEnumerator RunTimeLife()
        {
            while (view != null && view.Data != null)
            {
                float remaining = LobbyInviteData.Instance.GetRemainingSeconds(view.Data);
                float lifetime = view.Data.Lifetime > 0f ? view.Data.Lifetime : LobbyInviteData.InviteLifetimeSeconds;
                view.SetTimeLife(remaining / lifetime);
                if (remaining <= 0f) yield break;
                yield return null;
            }
        }

        /// <summary>Cập nhật dữ liệu (số thành viên...) mà không dựng lại thẻ, không reset thanh thời gian.</summary>
        public void Refresh(LobbyInviteDto data)
        {
            if (view == null) view = GetComponent<InviteItemView>();
            if (view != null && data != null) view.Bind(data);
        }

        public void PlayIn()
        {
            var group = GetComponent<CanvasGroup>();
            if (group == null) return;
            group.alpha = 0f;
            transform.localScale = Vector3.one * 0.9f;
            group.DOFade(1f, 0.2f).SetUpdate(true).SetLink(gameObject);
            transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Mờ dần rồi co chiều cao về 0 để các thẻ bên dưới trượt lên mượt, xong thì hủy thẻ.</summary>
        public void PlayOut()
        {
            var group = GetComponent<CanvasGroup>();
            var layout = GetComponent<LayoutElement>();
            if (view != null)
            {
                if (view.Btn_Accept != null) view.Btn_Accept.interactable = false;
                if (view.Btn_Reject != null) view.Btn_Reject.interactable = false;
            }
            if (group == null || layout == null || !gameObject.activeInHierarchy) { Destroy(gameObject); return; }

            var sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            sequence.Append(group.DOFade(0f, 0.18f));
            sequence.Append(DOTween.To(() => layout.preferredHeight, x => layout.preferredHeight = x, 0f, 0.18f));
            sequence.OnComplete(() => Destroy(gameObject));
        }
    }
}
