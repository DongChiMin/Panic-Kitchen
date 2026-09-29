using PanicKitchen.Data;
using TMPro;
using UnityEngine;

public class ProfileController : MonoBehaviour
{
    [SerializeField] private ProfileView view;
    [SerializeField] private GameObject accountViewObject;

    private ProfileResponseDto _currentProfile;
    private bool _isEditMode = false;

    private void OnEnable()
    {
        if (view == null) return;
        view.EditBtn?.onClick.AddListener(OnEditClicked);
        view.EditAvatarBtn?.onClick.AddListener(OnEditAvatarClicked);
        
        if (view.EditNameInput != null) view.EditNameInput.characterLimit = 10;
        if (view.EditDescInput != null) view.EditDescInput.characterLimit = 30;

        _isEditMode = false;
        SetModeUI(); 
        LoadProfileAsync();
    }

    private void OnDisable()
    {
        if (view == null) return;
        view.EditBtn?.onClick.RemoveListener(OnEditClicked);
        view.EditAvatarBtn?.onClick.RemoveListener(OnEditAvatarClicked);
    }

    private void SetModeUI()
    {
        if (view.PlayerNameText != null) view.PlayerNameText.gameObject.SetActive(!_isEditMode);
        if (view.PlayerDescText != null) view.PlayerDescText.gameObject.SetActive(!_isEditMode);

        if (view.EditNameInput != null) view.EditNameInput.gameObject.SetActive(_isEditMode);
        if (view.EditDescInput != null) view.EditDescInput.gameObject.SetActive(_isEditMode);
        
        if (view.EditAvatarBtn != null) view.EditAvatarBtn.gameObject.SetActive(_isEditMode);

        if (view.EditBtnText != null) 
        {
            view.EditBtnText.text = _isEditMode ? "SAVE" : "EDIT";
        }
    }

    private async void LoadProfileAsync()
    {
        _currentProfile = await ProfileClient.GetProfileAsync();
        if (_currentProfile != null)
        {
            view.SetViewModeData(_currentProfile.DisplayName, _currentProfile.Description, _currentProfile.Level, _currentProfile.TotalGames, _currentProfile.Stars);
        }
    }

    private async void OnEditClicked()
    {
        if (!_isEditMode)
        {
            _isEditMode = true;
            if (_currentProfile != null)
            {
                if (view.EditNameInput != null)
                {
                    view.EditNameInput.text = "";
                    if (view.EditNameInput.placeholder is TMP_Text placeholder)
                        placeholder.text = _currentProfile.DisplayName;
                }
                if (view.EditDescInput != null)
                {
                    view.EditDescInput.text = "";
                    if (view.EditDescInput.placeholder is TMP_Text placeholder)
                        placeholder.text = _currentProfile.Description;
                }
            }
            SetModeUI();
        }
        else
        {
            string newName = !string.IsNullOrEmpty(view.EditNameInput?.text) ? view.EditNameInput.text : _currentProfile?.DisplayName;
            string newDesc = !string.IsNullOrEmpty(view.EditDescInput?.text) ? view.EditDescInput.text : _currentProfile?.Description;
            string avatarUrl = _currentProfile?.AvatarUrl;

            bool success = await ProfileClient.UpdateProfileAsync(newName, avatarUrl, newDesc);
            if (success)
            {
                _isEditMode = false;
                SetModeUI();
                LoadProfileAsync();
            }
        }
    }

    private void OnEditAvatarClicked()
    {
    }
}
