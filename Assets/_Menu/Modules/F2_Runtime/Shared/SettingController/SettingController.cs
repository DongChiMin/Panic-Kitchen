using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
namespace PanicKitchen.Menu.Runtime
{
    public class SettingController : MonoBehaviour
    {
        [SerializeField] private SettingPanel view;
        [SerializeField] private MenuPanelEvent settingPanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;


        private void OnEnable()
        {
            if (view == null) return;
            
            view.BackBtn.onClick.AddListener(OnBackClicked);
            view.SaveBtn.onClick.AddListener(OnSaveClicked);
            if (view.DefaultBtn != null) view.DefaultBtn.onClick.AddListener(OnDefaultClicked);
            
            view.MusicSlider.onValueChanged.AddListener(OnBgmChanged);
            view.SFXSlider.onValueChanged.AddListener(OnSfxChanged);

            if (SettingManager.Instance != null)
            {
                view.MusicSlider.value = SettingManager.Instance.MusicVolume;
                view.SFXSlider.value = SettingManager.Instance.SfxVolume;
            }
        }

        private void OnDisable()
        {
            if (view == null) return;

            view.BackBtn.onClick.RemoveListener(OnBackClicked);
            view.SaveBtn.onClick.RemoveListener(OnSaveClicked);
            if (view.DefaultBtn != null) view.DefaultBtn.onClick.RemoveListener(OnDefaultClicked);
            
            view.MusicSlider.onValueChanged.RemoveListener(OnBgmChanged);
            view.SFXSlider.onValueChanged.RemoveListener(OnSfxChanged);
        }

        public void OnBackClicked()
        {
            SettingManager.Instance?.RevertSettings();
            
            settingPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }

        public void OnSaveClicked()
        {
            SettingManager.Instance?.SaveSettings();
            
            settingPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }

        public void OnDefaultClicked()
        {
            if (SettingManager.Instance != null)
            {
                SettingManager.Instance.ResetToDefault();
                view.MusicSlider.value = SettingManager.Instance.MusicVolume;
                view.SFXSlider.value = SettingManager.Instance.SfxVolume;
            }
        }

        public void OnBgmChanged(float value)
        {
            SettingManager.Instance?.SetMusicVolume(value);
        }

        public void OnSfxChanged(float value)
        {
            SettingManager.Instance?.SetSfxVolume(value);
        }
    }

}
