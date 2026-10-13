using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Network.Gameplay;

namespace PanicKitchen.Gameplay.UI
{
    public class SettingButtonUI : MonoBehaviour
    {
        [SerializeField] private Button _settingButton;
        [SerializeField] private SettingPanelEvent _settingPanelRequestOpenEvent;

        void OnEnable()
        {
            _settingButton.onClick.AddListener(HandleSettingButtonClicked);
        }

        void OnDisable()
        {
            _settingButton.onClick.RemoveListener(HandleSettingButtonClicked);
        }

        private void HandleSettingButtonClicked()
        {
            _settingPanelRequestOpenEvent.Raise();
        }
    }
}
