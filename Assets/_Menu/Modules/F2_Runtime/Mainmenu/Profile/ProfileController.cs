using PanicKitchen.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileController : MonoBehaviour
{
    [SerializeField] private ProfileView view;
    [SerializeField] private GameObject accountViewObject;

    private ProfileResponseDto _currentProfile;
    private bool _isEditMode = false;

    // Ảnh avatar mới mà user đã chọn (chưa upload)
    private byte[] _pendingAvatarBytes;
    private string _pendingAvatarFileName;

    private void OnEnable()
    {
        if (view == null) return;
        view.EditBtn?.onClick.AddListener(OnEditClicked);
        view.EditAvatarBtn?.onClick.AddListener(OnEditAvatarClicked);

        if (view.EditNameInput != null) view.EditNameInput.characterLimit = 50;
        if (view.EditDescInput != null) view.EditDescInput.characterLimit = 30;

        _isEditMode = false;
        _pendingAvatarBytes = null;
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
            view.EditBtnText.text = _isEditMode ? "SAVE" : "EDIT";
    }

    private async void LoadProfileAsync()
    {
        _currentProfile = await ProfileClient.GetProfileAsync();
        if (_currentProfile == null) return;

        view.SetViewModeData(
            _currentProfile.FullName,
            _currentProfile.Description,
            _currentProfile.MaxStage,
            _currentProfile.TotalPlayed,
            _currentProfile.TotalStars);

        // Tải và hiển thị avatar
        if (!string.IsNullOrEmpty(_currentProfile.AvatarUrl))
        {
            var texture = await ProfileClient.DownloadAvatarAsync(_currentProfile.AvatarUrl);
            if (texture != null && view.AvatarImage != null)
            {
                var sprite = Sprite.Create(
                    texture,
                    new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f));
                view.AvatarImage.sprite = sprite;
            }
        }
    }

    private async void OnEditClicked()
    {
        if (!_isEditMode)
        {
            // Vào chế độ Edit
            _isEditMode = true;
            _pendingAvatarBytes = null; // Reset ảnh chờ

            if (_currentProfile != null)
            {
                if (view.EditNameInput != null)
                {
                    view.EditNameInput.text = "";
                    if (view.EditNameInput.placeholder is TMP_Text placeholderName)
                        placeholderName.text = _currentProfile.FullName;
                }
                if (view.EditDescInput != null)
                {
                    view.EditDescInput.text = "";
                    if (view.EditDescInput.placeholder is TMP_Text placeholderDesc)
                        placeholderDesc.text = _currentProfile.Description;
                }
            }
            SetModeUI();
        }
        else
        {
            // SAVE: gộp đổi tên, description, và avatar (nếu có) vào 1 request
            string newName = !string.IsNullOrEmpty(view.EditNameInput?.text)
                ? view.EditNameInput.text
                : _currentProfile?.FullName;
            string newDesc = view.EditDescInput?.text ?? _currentProfile?.Description;

            // Gọi API (multipart: text fields + file nếu có)
            string newAvatarUrl = await ProfileClient.UpdateProfileAsync(
                newName,
                newDesc,
                _pendingAvatarBytes,       // null = không upload ảnh mới
                _pendingAvatarFileName ?? "avatar.jpg");

            if (newAvatarUrl != null) // null = thất bại, "" = thành công nhưng không có ảnh mới
            {
                _pendingAvatarBytes = null;
                _isEditMode = false;
                SetModeUI();
                LoadProfileAsync(); // Reload để lấy data mới nhất
            }
        }
    }

    /// <summary>
    /// Được gọi khi user bấm nút Edit Avatar.
    /// Mở hộp thoại chọn file ảnh từ máy bằng NativeFilePicker.
    /// Sau khi chọn xong, ảnh được lưu vào _pendingAvatarBytes để upload cùng lúc với Save.
    /// </summary>
    private void OnEditAvatarClicked()
    {
        NativeFilePicker.PickFile((path) =>
        {
            if (string.IsNullOrEmpty(path))
            {
                Debug.Log("[ProfileController] Pick file cancelled.");
                return;
            }

            Debug.Log($"[ProfileController] Picked file: {path}");
            _pendingAvatarBytes = System.IO.File.ReadAllBytes(path);
            _pendingAvatarFileName = System.IO.Path.GetFileName(path);

            // Preview ảnh ngay trên UI trước khi upload
            var tex = new Texture2D(2, 2);
            tex.LoadImage(_pendingAvatarBytes);
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f);
            if (view.AvatarImage != null) view.AvatarImage.sprite = sprite;

        }, new string[] { NativeFilePicker.ConvertExtensionToFileType("png"), NativeFilePicker.ConvertExtensionToFileType("jpg"), NativeFilePicker.ConvertExtensionToFileType("jpeg") });
    }
}
