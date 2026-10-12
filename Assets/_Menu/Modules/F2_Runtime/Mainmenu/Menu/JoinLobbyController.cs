using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class JoinLobbyController : MonoBehaviour
    {
        [SerializeField] private JoinLobbyView view;
        [SerializeField] private PanelController panelController;

        private void Awake()
        {
            if (view == null) view = GetComponent<JoinLobbyView>();
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<JoinLobbyView>();
            if (view != null)
            {
                if (view.BTN_Join != null) view.BTN_Join.onClick.AddListener(OnJoinClicked);
                if (view.BTN_Back != null) view.BTN_Back.onClick.AddListener(OnBackClicked);

                view.SetInteractable(true);
                view.SetStatus(string.Empty);
                if (view.IF_Code != null) view.IF_Code.text = string.Empty;
            }
        }

        private void OnDisable()
        {
            if (view != null)
            {
                if (view.BTN_Join != null) view.BTN_Join.onClick.RemoveListener(OnJoinClicked);
                if (view.BTN_Back != null) view.BTN_Back.onClick.RemoveListener(OnBackClicked);
            }
        }

        private void OnBackClicked()
        {
            if (panelController == null)
                panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);

            if (panelController != null)
            {
                panelController.SetOnMainMenu(MainMenu.Menu);
            }
        }

        private async void OnJoinClicked()
        {
            if (view == null) return;

            string code = view.IF_Code != null ? view.IF_Code.text : string.Empty;
            if (string.IsNullOrWhiteSpace(code))
            {
                view.SetStatus("Vui lòng nhập mã phòng.", true);
                return;
            }

            code = code.Trim();
            if (code.Length != 6 && !code.Contains("."))
            {
                view.SetStatus("Mã phòng không hợp lệ (gồm 6 chữ số).", true);
                return;
            }

            view.SetInteractable(false);
            view.SetStatus("Đang tìm và kết nối tới phòng...", false);

            await LobbyManager.JoinLobbyAsync(code, (success, error) =>
            {
                if (view == null) return;

                if (success)
                {
                    view.SetStatus("Kết nối thành công! Đang vào phòng...", false);
                    view.SetInteractable(true);
                }
                else
                {
                    view.SetInteractable(true);
                    view.SetStatus(error ?? "Không thể tham gia phòng.", true);
                }
            });
        }
    }
}

