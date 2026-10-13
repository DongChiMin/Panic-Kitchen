using UnityEngine;
using UnityEngine.EventSystems;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Core;
using System;
using System.Collections;

namespace PanicKitchen.Menu.Runtime
{
    [RequireComponent(typeof(PlayerItemView))]
    public class PlayerItemController : MonoBehaviour, IPointerClickHandler, IPointerDownHandler
    {
        private const float InviteCooldownSeconds = 15f;

        [SerializeField] private PlayerItemView view;
        [SerializeField] private PanelController panelController;

        private Coroutine _inviteCooldownRoutine;
        private CanvasGroup _inviteButtonCanvasGroup;

        public PlayerItemView View => view;

        public event Action<PlayerItemView> OnInfoClicked;
        public event Action<PlayerItemView> OnJoinLobbyClicked;
        public event Action<PlayerItemView> OnAddFriendClicked;
        public event Action<PlayerItemView> OnUnFriendClicked;
        public event Action<PlayerItemView> OnInviteClicked;

        public void OnPointerClick(PointerEventData eventData)
        {
        }

        public void OnPointerDown(PointerEventData eventData)
        {
        }

        private void Awake()
        {
            if (view == null) view = GetComponent<PlayerItemView>();
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<PlayerItemView>();
            if (view == null) return;
            
            if (view.Btn_Info != null) view.Btn_Info.onClick.AddListener(HandleInfoClick);
            if (view.Btn_JoinLobby != null) view.Btn_JoinLobby.onClick.AddListener(HandleJoinLobbyClick);
            if (view.Btn_AddFriend != null) view.Btn_AddFriend.onClick.AddListener(HandleAddFriendClick);
            if (view.Btn_UnFriend != null) view.Btn_UnFriend.onClick.AddListener(HandleUnFriendClick);
            if (view.Btn_Invite != null) view.Btn_Invite.onClick.AddListener(HandleInviteClick);
        }

        private void OnDisable()
        {
            if (_inviteCooldownRoutine != null)
            {
                StopCoroutine(_inviteCooldownRoutine);
                _inviteCooldownRoutine = null;
                SetInviteButtonCooldown(false);
            }

            if (view == null) return;

            if (view.Btn_Info != null) view.Btn_Info.onClick.RemoveListener(HandleInfoClick);
            if (view.Btn_JoinLobby != null) view.Btn_JoinLobby.onClick.RemoveListener(HandleJoinLobbyClick);
            if (view.Btn_AddFriend != null) view.Btn_AddFriend.onClick.RemoveListener(HandleAddFriendClick);
            if (view.Btn_UnFriend != null) view.Btn_UnFriend.onClick.RemoveListener(HandleUnFriendClick);
            if (view.Btn_Invite != null) view.Btn_Invite.onClick.RemoveListener(HandleInviteClick);
        }

        public void Setup(PlayerSearchResultDto data, PlayerItemMode mode, PanelController pController = null)
        {
            if (view == null) view = GetComponent<PlayerItemView>();
            if (pController != null) panelController = pController;
            else if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
            if (view != null) view.Bind(data, mode);
        }

        private void HandleInfoClick()
        {
            if (panelController == null)
                panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);

            if (panelController != null && view != null && view.Data != null)
            {
                ProfileController targetProfileController = null;

                if (panelController.IsInLobby)
                {
                    if (panelController.ProfileLPanel != null)
                    {
                        targetProfileController = panelController.ProfileLPanel.GetComponent<ProfileController>();
                    }

                    if (targetProfileController == null)
                    {
                        var allProfiles = FindObjectsByType<ProfileController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                        foreach (var pc in allProfiles)
                        {
                            if (panelController.LobbyMenuTransform != null && pc.transform.IsChildOf(panelController.LobbyMenuTransform))
                            {
                                targetProfileController = pc;
                                break;
                            }
                        }
                    }

                    if (targetProfileController != null)
                    {
                        targetProfileController.targetUserId = view.Data.UserId;
                    }

                    panelController.SetOnLobbyMenu(LobbyMenu.Profile);
                    targetProfileController?.LoadProfileAsync();
                }
                else
                {
                    if (panelController.ProfilePanel != null)
                    {
                        targetProfileController = panelController.ProfilePanel.GetComponent<ProfileController>();
                    }

                    if (targetProfileController == null)
                    {
                        targetProfileController = FindAnyObjectByType<ProfileController>(FindObjectsInactive.Include);
                    }

                    if (targetProfileController != null)
                    {
                        targetProfileController.targetUserId = view.Data.UserId;
                    }

                    var friendCtrl = GetComponentInParent<FriendController>(true);
                    if (friendCtrl != null)
                    {
                        friendCtrl.gameObject.SetActive(false);
                    }
                    else
                    {
                        var addFriendCtrl = GetComponentInParent<AddFriendController>(true);
                        if (addFriendCtrl != null)
                        {
                            addFriendCtrl.gameObject.SetActive(false);
                        }
                    }

                    panelController.SetOnMainMenu(Core.MainMenu.Profile);
                    targetProfileController?.LoadProfileAsync();
                }
            }
            OnInfoClicked?.Invoke(view);
        }

        private async void HandleJoinLobbyClick()
        {
            if (view == null || view.Data == null) return;
            string roomId = view.Data.CurrentRoomId;
            if (string.IsNullOrEmpty(roomId))
            {
                Debug.LogWarning($"[PlayerItemController] Người chơi {view.Data.FullName} không có mã phòng hợp lệ.");
                return;
            }

            Debug.Log($"Đang tham gia phòng {roomId} của {view.Data.FullName}");

            var friendCtrl = GetComponentInParent<FriendController>(true);

            await PanicKitchen.Menu.Core.LobbyManager.JoinLobbyAsync(roomId, (success, err) =>
            {
                if (success)
                {
                    if (friendCtrl != null)
                    {
                        friendCtrl.Exit();
                    }
                    OnJoinLobbyClicked?.Invoke(view);
                }
                else
                {
                    Debug.LogError($"[PlayerItemController] Vào phòng thất bại: {err}");
                }
            });
        }

        private async void HandleAddFriendClick()
        {
            if (view == null || view.Data == null) return;
            Debug.Log($"Add Friend requested for {view.Data.FullName}");
            bool success = await FriendRequestData.Instance.SendAsync(view.Data.UserId);
            if (success)
            {
                Debug.Log("Friend request sent successfully.");
                OnAddFriendClicked?.Invoke(view);
            }
        }

        private async void HandleUnFriendClick()
        {
            if (view == null || view.Data == null) return;
            Debug.Log($"Unfriend requested for {view.Data.FullName}");
            bool success = await FriendRequestData.Instance.RemoveFriendAsync(view.Data.UserId);
            if (success)
            {
                Debug.Log("Unfriended successfully.");
                OnUnFriendClicked?.Invoke(view);
            }
        }

        private async void HandleInviteClick()
        {
            if (view == null || view.Data == null) return;
            if (_inviteCooldownRoutine != null) return;

            StartInviteCooldown();
            Debug.Log($"Invite requested for {view.Data.FullName} ({view.Data.UserId})");
            bool success = await LobbyInviteData.Instance.SendAsync(view.Data.UserId);
            if (success)
            {
                Debug.Log($"[PlayerItemController] Lobby invite sent to {view.Data.FullName}");
            }
            OnInviteClicked?.Invoke(view);
        }

        private void StartInviteCooldown()
        {
            SetInviteButtonCooldown(true);
            _inviteCooldownRoutine = StartCoroutine(ReleaseInviteButtonAfterCooldown());
        }

        private IEnumerator ReleaseInviteButtonAfterCooldown()
        {
            yield return new WaitForSecondsRealtime(InviteCooldownSeconds);
            _inviteCooldownRoutine = null;
            SetInviteButtonCooldown(false);
        }

        private void SetInviteButtonCooldown(bool isCoolingDown)
        {
            if (view == null || view.Btn_Invite == null) return;

            if (_inviteButtonCanvasGroup == null)
            {
                _inviteButtonCanvasGroup = view.Btn_Invite.GetComponent<CanvasGroup>();
                if (_inviteButtonCanvasGroup == null)
                    _inviteButtonCanvasGroup = view.Btn_Invite.gameObject.AddComponent<CanvasGroup>();
            }

            view.Btn_Invite.interactable = !isCoolingDown;
            _inviteButtonCanvasGroup.alpha = isCoolingDown ? 0.45f : 1f;
        }
    }
}
