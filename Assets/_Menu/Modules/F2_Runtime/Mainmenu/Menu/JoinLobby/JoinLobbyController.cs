using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class JoinLobbyController : MonoBehaviour
    {
        [SerializeField] private JoinLobbyView view;
        [SerializeField] private MenuPanelEvent joinLobbyPanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;

        private void Awake()
        {
            if (view == null) view = GetComponent<JoinLobbyView>();
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<JoinLobbyView>();
            if (view != null)
            {
                if (view.BTN_Join != null) view.BTN_Join.onClick.AddListener(OnJoinClicked);
                if (view.BTN_Back != null) view.BTN_Back.onClick.AddListener(OnBackClicked);

                view.SetInteractable(true);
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
            joinLobbyPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }

        private async void OnJoinClicked()
        {
            if (view == null) return;

            string code = view.IF_Code != null ? view.IF_Code.text : string.Empty;
            if (string.IsNullOrWhiteSpace(code))
            {
                DongChiMin.Shared.ToastData.Error("Please enter a room code.");
                return;
            }

            code = code.Trim();
            if (code.Length != 6 && !code.Contains("."))
            {
                DongChiMin.Shared.ToastData.Error("That room code isn't valid. Room codes are 6 characters long.");
                return;
            }

            view.SetInteractable(false);
            var label = view.BTN_Join != null ? view.BTN_Join.GetComponentInChildren<TMPro.TMP_Text>(true) : null;
            string originalLabel = label != null ? label.text : null;
            if (label != null) label.text = "Sending…";

            try
            {
                await JoinRequestFlow.RequestAsync(code, (success, error) =>
                {
                    if (!success)
                        DongChiMin.Shared.ToastData.Error(string.IsNullOrWhiteSpace(error) ? "Couldn't join that room. Check the code and try again." : error);
                }, () =>
                {
                    if (label != null) label.text = "Waiting for host…";
                });
            }
            catch (System.Exception exception)
            {
                DongChiMin.Shared.ToastData.Error(exception.Message);
            }
            finally
            {
                if (label != null) label.text = originalLabel;
                if (view != null) view.SetInteractable(true);
            }
        }
    }
}

