using PanicKitchen.Network.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay
{
    public class ReportButtonUI : MonoBehaviour
    {
        [SerializeField] private ReportPanelEvent _reportPanelRequestOpenEvent;
    
        [SerializeField] private Button button;

        void OnEnable()
        {
            button.onClick.AddListener(HandleReportButtonClicked);
        }

        void OnDisable()
        {
            button.onClick.RemoveListener(HandleReportButtonClicked);
        }

        private void HandleReportButtonClicked()
        {
            _reportPanelRequestOpenEvent.Raise("PLayer1");
        }
    }
}
