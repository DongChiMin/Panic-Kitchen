using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class ProfileUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private ProfileView view;
        [SerializeField] private ProfileController profileController;
        private void Awake()
        {
            if (view == null) view = GetComponent<ProfileView>();
            if (profileController == null)
                profileController = GetComponent<ProfileController>();
            if (profileController != null) profileController.enabled = false;
        }

        private void OnEnable()
        {
            if (panelEvent != null)
                panelEvent.Register(HandlePanelCommand);
        }

        private void OnDisable()
        {
            if (panelEvent != null)
                panelEvent.Unregister(HandlePanelCommand);
        }

        private void HandlePanelCommand(MenuPanelCommand command)
        {
            if (view == null)
            {
                Debug.LogError("ProfileUIController has no ProfileView target.", this);
                command.onComplete?.Invoke();
                return;
            }

            if (command.action == MenuPanelAction.Open)
            {
                if (profileController != null)
                    profileController.IsFromLobby = LobbyData.Instance != null &&
                                                    !string.IsNullOrEmpty(LobbyData.Instance.LobbyCode);
                bool alreadyOpen = profileController != null && profileController.enabled;
                if (profileController != null)
                    profileController.targetUserId = command.targetUserId;
                view.Show();
                if (profileController != null && !profileController.enabled)
                    profileController.enabled = true;
                else if (alreadyOpen)
                    profileController?.LoadProfileAsync();
            }
            else
            {
                if (profileController != null) profileController.enabled = false;
                view.Hide(command.onComplete);
            }
        }
    }
}
