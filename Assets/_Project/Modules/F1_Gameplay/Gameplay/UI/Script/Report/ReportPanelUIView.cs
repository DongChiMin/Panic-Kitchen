using DongChiMin.Shared;
using PanicKitchen.Network.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay
{
    public class ReportPanelUIView : BasePanel
    {
        public Button CloseButton => _closeButton;
        
        [Header("UI References")]
        [SerializeField] private Button _closeButton;
        [SerializeField] private TextMeshProUGUI _playerNameText;
        [SerializeField] private GameObject _panel;
        [SerializeField] private GameObject _background;
        public void Setup(string playerName)
        {
            _playerNameText.text = playerName;
        }
    }
}
