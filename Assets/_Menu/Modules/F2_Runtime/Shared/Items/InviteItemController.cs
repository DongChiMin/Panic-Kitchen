using System;
using UnityEngine;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;

namespace PanicKitchen.Menu.Runtime
{
    [RequireComponent(typeof(InviteItemView))]
    public class InviteItemController : MonoBehaviour
    {
        [SerializeField] private InviteItemView view;
        private Coroutine _timeLifeRoutine;

        public InviteItemView View => view;

        public event Action<InviteItemView> OnAcceptClicked;
        public event Action<InviteItemView> OnRejectClicked;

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
            StartLifetimeIfReady();
        }

        private void OnDisable()
        {
            if (_timeLifeRoutine != null)
            {
                StopCoroutine(_timeLifeRoutine);
                _timeLifeRoutine = null;
            }
            if (view == null) return;

            if (view.Btn_Accept != null) view.Btn_Accept.onClick.RemoveListener(HandleAcceptClick);
            if (view.Btn_Reject != null) view.Btn_Reject.onClick.RemoveListener(HandleRejectClick);
        }

        public void Setup(LobbyInviteDto data)
        {
            if (view == null) view = GetComponent<InviteItemView>();
            if (view == null) return;
            view.Bind(data);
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
            else
            {
                if (view != null && view.Btn_Accept != null) view.Btn_Accept.interactable = true;
                if (view != null && view.Btn_Reject != null) view.Btn_Reject.interactable = true;
            }

            OnAcceptClicked?.Invoke(view);
        }

        private void HandleRejectClick()
        {
            if (view == null || view.Data == null) return;

            _ = LobbyInviteData.Instance.RejectAsync(view.Data.InviteId);
            OnRejectClicked?.Invoke(view);
        }

        private System.Collections.IEnumerator RunTimeLife()
        {
            while (view != null && view.Data != null)
            {
                float remaining = LobbyInviteData.Instance.GetRemainingSeconds(view.Data);
                view.SetTimeLife(remaining / LobbyInviteData.InviteLifetimeSeconds);
                if (remaining <= 0f)
                {
                    string inviteId = view.Data.InviteId;
                    _ = LobbyInviteData.Instance.ExpireAsync(inviteId);
                    yield break;
                }
                yield return null;
            }
        }
    }
}
