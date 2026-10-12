using UnityEngine;
using UnityEngine.EventSystems;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Data;
using System;

namespace PanicKitchen.Menu.Runtime
{
    [RequireComponent(typeof(RequestItemView))]
    public class RequestItemController : MonoBehaviour, IPointerClickHandler, IPointerDownHandler
    {
        [SerializeField] private RequestItemView view;
        [SerializeField] private PanelController panelController;

        public RequestItemView View => view;

        public event Action<RequestItemView> OnInfoClicked;
        public event Action<RequestItemView> OnAcceptClicked;
        public event Action<RequestItemView> OnRejectClicked;

        public void OnPointerClick(PointerEventData eventData)
        {
        }

        public void OnPointerDown(PointerEventData eventData)
        {
        }

        private void Awake()
        {
            if (view == null) view = GetComponent<RequestItemView>();
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<RequestItemView>();
            if (view == null) return;

            if (view.Btn_Info != null) view.Btn_Info.onClick.AddListener(HandleInfoClick);
            if (view.Btn_Accept != null) view.Btn_Accept.onClick.AddListener(HandleAcceptClick);
            if (view.Btn_Reject != null) view.Btn_Reject.onClick.AddListener(HandleRejectClick);
        }

        private void OnDisable()
        {
            if (view == null) return;

            if (view.Btn_Info != null) view.Btn_Info.onClick.RemoveListener(HandleInfoClick);
            if (view.Btn_Accept != null) view.Btn_Accept.onClick.RemoveListener(HandleAcceptClick);
            if (view.Btn_Reject != null) view.Btn_Reject.onClick.RemoveListener(HandleRejectClick);
        }

        public void Setup(FriendRequestDto data, PanelController pController = null)
        {
            if (view == null) view = GetComponent<RequestItemView>();
            if (pController != null) panelController = pController;
            else if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
            if (view != null) view.Bind(data);
        }

        private void HandleInfoClick()
        {
            if (panelController == null)
                panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);

            if (panelController != null && view != null && view.Data != null)
            {
                var profileController = FindAnyObjectByType<ProfileController>(FindObjectsInactive.Include);
                bool wasAlreadyActive = profileController != null && profileController.gameObject.activeInHierarchy;
                if (profileController != null)
                {
                    profileController.targetUserId = view.Data.UserId;
                }

                var notificationView = GetComponentInParent<NotificationView>(true);
                if (notificationView != null)
                {
                    notificationView.gameObject.SetActive(false);
                }

                var friendCtrl = GetComponentInParent<FriendController>(true);
                if (friendCtrl != null)
                {
                    friendCtrl.gameObject.SetActive(false);
                }

                panelController.SetOnMainMenu(Core.MainMenu.Profile);

                if (wasAlreadyActive && profileController != null)
                {
                    profileController.LoadProfileAsync();
                }
            }
            OnInfoClicked?.Invoke(view);
        }

        private async void HandleAcceptClick()
        {
            if (view == null || view.Data == null) return;
            Debug.Log($"Accepting friend request from {view.Data.FullName} (RequestId: {view.Data.RequestId})");
            bool success = await NotificationData.Instance.AcceptFriendRequestAsync(view.Data.RequestId);
            if (success)
            {
                view.SetRequestStatus("Accepted");
                OnAcceptClicked?.Invoke(view);
            }
        }

        private async void HandleRejectClick()
        {
            if (view == null || view.Data == null) return;
            Debug.Log($"Rejecting friend request from {view.Data.FullName} (RequestId: {view.Data.RequestId})");
            bool success = await NotificationData.Instance.RejectFriendRequestAsync(view.Data.RequestId);
            if (success)
            {
                view.SetRequestStatus("Rejected");
                OnRejectClicked?.Invoke(view);
            }
        }
    }
}
