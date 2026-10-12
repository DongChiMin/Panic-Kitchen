using System;
using UnityEngine;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    [RequireComponent(typeof(InviteItemView))]
    public class InviteItemController : MonoBehaviour
    {
        [SerializeField] private InviteItemView view;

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
        }

        private void OnDisable()
        {
            if (view == null) return;

            if (view.Btn_Accept != null) view.Btn_Accept.onClick.RemoveListener(HandleAcceptClick);
            if (view.Btn_Reject != null) view.Btn_Reject.onClick.RemoveListener(HandleRejectClick);
        }

        public void Setup(LobbyInviteDto data)
        {
            if (view == null) view = GetComponent<InviteItemView>();
            if (view != null) view.Bind(data);
        }

        private async void HandleAcceptClick()
        {
            if (view == null || view.Data == null) return;

            Debug.Log($"[InviteItemController] Accept clicked for invite {view.Data.InviteId} to lobby {view.Data.LobbyCode}");
            
            // Disable buttons during processing to prevent duplicate requests
            if (view.Btn_Accept != null) view.Btn_Accept.interactable = false;
            if (view.Btn_Reject != null) view.Btn_Reject.interactable = false;

            bool success = await NotificationData.Instance.AcceptLobbyInviteAsync(view.Data, (ok, errorMsg) =>
            {
                if (!ok)
                {
                    Debug.LogWarning($"[InviteItemController] Cannot accept invite: {errorMsg}");
                }
            });

            OnAcceptClicked?.Invoke(view);
        }

        private void HandleRejectClick()
        {
            if (view == null || view.Data == null) return;

            Debug.Log($"[InviteItemController] Reject clicked for invite {view.Data.InviteId}");
            NotificationData.Instance.RejectLobbyInvite(view.Data.InviteId);
            OnRejectClicked?.Invoke(view);
        }
    }
}
