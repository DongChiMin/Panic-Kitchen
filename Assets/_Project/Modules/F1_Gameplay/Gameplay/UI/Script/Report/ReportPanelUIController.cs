using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Gameplay
{
    public class ReportPanelUIController : MonoBehaviour
    {
        [SerializeField] private ReportPanelUIView _view;
        [SerializeField] private ReportPanelEvent _reportPanelRequestOpenEvent;

        void OnEnable()
        {
            _view.CloseButton.onClick.AddListener(HandleCloseButtonClicked);
            _reportPanelRequestOpenEvent.Register(HandleReportPanelRequestOpen);
        }

        void OnDisable()
        {
            _view.CloseButton.onClick.RemoveListener(HandleCloseButtonClicked);
            _reportPanelRequestOpenEvent.Unregister(HandleReportPanelRequestOpen);
        }

        private void HandleCloseButtonClicked()
        {
            _view.Hide();
        }

        private void HandleReportPanelRequestOpen(string playerName)
        {
            string title = "Report " + playerName;
            _view.Setup(title);
            _view.Show();
    
        }
    }
}
