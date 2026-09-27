using PanicKitchen.UI;
using UnityEngine;

public class SettingController : MonoBehaviour
{
    [SerializeField] private SettingPanel panel;
    [SerializeField] private AudioManager audioManager;

    public static SettingController Instance { get; private set; }

    public void OnBackClicked()
    {
        AudioManager.Instance.RevertSettings();

    }

    public void OnSaveClicked()
    {
        AudioManager.Instance.SaveSettings();

    }

    public void OnBgmChanged(float value)
    {
        AudioManager.Instance.SetMusicVolume(value);
    }

    public void OnSfxChanged(float value)
    {
        AudioManager.Instance.SetSfxVolume(value);
    }

    private void OnEnable()
    {
        if (panel == null) return;
        panel.BackBtn?.onClick.AddListener(OnBackClicked);
        panel.SaveBtn?.onClick.AddListener(OnSaveClicked);
        panel.MusicSlider?.onValueChanged.AddListener(OnBgmChanged);
        panel.SFXSlider?.onValueChanged.AddListener(OnSfxChanged);

        if (AudioManager.Instance != null && AudioManager.Instance.Current != null)
        {
            if (panel.MusicSlider != null) panel.MusicSlider.value = AudioManager.Instance.Current.musicVolume;
            if (panel.SFXSlider != null) panel.SFXSlider.value = AudioManager.Instance.Current.sfxVolume;
        }
    }

    private void OnDisable()
    {
        if (panel == null) return;
        panel.BackBtn?.onClick.RemoveListener(OnBackClicked);
        panel.SaveBtn?.onClick.RemoveListener(OnSaveClicked);
        panel.MusicSlider?.onValueChanged.RemoveListener(OnBgmChanged);
        panel.SFXSlider?.onValueChanged.RemoveListener(OnSfxChanged);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
