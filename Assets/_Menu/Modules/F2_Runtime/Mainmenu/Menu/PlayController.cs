using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class PlayController : MonoBehaviour
    {
        [SerializeField] private PlayView view;
        [SerializeField] private PanelController panelController;

        private void Awake()
        {
            if (view == null) view = GetComponent<PlayView>();
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<PlayView>();
            if (view != null)
            {
                if (view.CreateLobbyBtn != null) view.CreateLobbyBtn.onClick.AddListener(OnCreateLobbyClicked);
                if (view.JoinLobbyBtn != null) view.JoinLobbyBtn.onClick.AddListener(OnJoinLobbyClicked);
                if (view.BackBtn != null) view.BackBtn.onClick.AddListener(OnBackClicked);
            }
        }

        private void OnDisable()
        {
            if (view != null)
            {
                if (view.CreateLobbyBtn != null) view.CreateLobbyBtn.onClick.RemoveListener(OnCreateLobbyClicked);
                if (view.JoinLobbyBtn != null) view.JoinLobbyBtn.onClick.RemoveListener(OnJoinLobbyClicked);
                if (view.BackBtn != null) view.BackBtn.onClick.RemoveListener(OnBackClicked);
            }
        }

        private void OnBackClicked()
        {
            if (panelController != null)
            {
                panelController.SetOnMainMenu(MainMenu.Menu);
            }
        }

        private void OnJoinLobbyClicked()
        {
            if (panelController != null)
            {
                panelController.SetOnMainMenu(MainMenu.JoinLobby);
            }
        }

        private async void OnCreateLobbyClicked()
        {
            if (view != null && view.CreateLobbyBtn != null)
                view.CreateLobbyBtn.interactable = false;

            await LobbyManager.CreateLobbyAsync(4, (success, error) =>
            {
                if (view != null && view.CreateLobbyBtn != null)
                    view.CreateLobbyBtn.interactable = true;

                if (!success)
                {
                    Debug.LogError($"[PlayController] Tạo phòng thất bại: {error}");
                }
            });
        }
    }
}
