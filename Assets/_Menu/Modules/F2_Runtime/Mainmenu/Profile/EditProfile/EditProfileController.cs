using DongChiMin.Shared;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class EditProfileController : MonoBehaviour
    {
        [SerializeField] private EditProfileView view;
        [SerializeField] private ProfileController profileController;
        [SerializeField] private MenuPanelEvent editProfilePanelEvent;

        private const int MaxAvatarBytes = 5 * 1024 * 1024; // khớp giới hạn của backend

        private byte[] _pendingAvatarBytes;
        private string _pendingAvatarFileName;
        private Sprite _pendingAvatarSprite;

        private void OnEnable()
        {
            view.BTN_Save.onClick.AddListener(OnSaveClicked);
            view.BTN_Cancel.onClick.AddListener(OnCloseClicked);
            view.BTN_Exit.onClick.AddListener(OnCloseClicked);
            view.BTN_ChangeAvatar.onClick.AddListener(OnChangeAvatarClicked);

            _pendingAvatarBytes = null;
            var profile = profileController.CurrentProfile;
            view.SetData(profile?.FullName, profile?.Description, profileController.CurrentAvatar);
        }

        private void OnDisable()
        {
            view.BTN_Save.onClick.RemoveListener(OnSaveClicked);
            view.BTN_Cancel.onClick.RemoveListener(OnCloseClicked);
            view.BTN_Exit.onClick.RemoveListener(OnCloseClicked);
            view.BTN_ChangeAvatar.onClick.RemoveListener(OnChangeAvatarClicked);
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private bool _pickingAvatar;

        // NativeFilePicker không hỗ trợ bản build PC nên dùng hộp thoại của Windows.
        private async void OnChangeAvatarClicked()
        {
            if (_pickingAvatar) return;
            _pickingAvatar = true;
            try
            {
                string path = await WindowsFileDialog.OpenFileAsync("Choose your avatar", "Images", "*.png;*.jpg;*.jpeg");
                if (this == null || !isActiveAndEnabled) return; // panel đã đóng trong lúc chọn ảnh
                OnAvatarPicked(path);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[EditProfile] Pick avatar failed: {ex.Message}");
                ToastData.Error("Couldn't open that image. Please try again.");
            }
            finally
            {
                _pickingAvatar = false;
            }
        }
#else
        private void OnChangeAvatarClicked() => NativeFilePicker.PickFile(OnAvatarPicked, "image/*");
#endif

        private void OnAvatarPicked(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            var bytes = System.IO.File.ReadAllBytes(path);
            if (bytes.Length > MaxAvatarBytes)
            {
                ToastData.Error($"Avatar must be under 5MB (yours is {bytes.Length / 1048576f:0.0}MB).");
                return;
            }
            var texture = new Texture2D(2, 2);
            if (!texture.LoadImage(bytes))
            {
                ToastData.Error("That file isn't a valid image. Please choose a PNG or JPG.");
                return;
            }
            _pendingAvatarBytes = bytes;
            _pendingAvatarFileName = System.IO.Path.GetFileName(path);
            _pendingAvatarSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            view.SetAvatar(_pendingAvatarSprite);
        }

        private void OnCloseClicked()
        {
            var profile = profileController.CurrentProfile;
            bool dirty = _pendingAvatarBytes != null || (profile != null && view.IsDirty(profile.FullName, profile.Description));
            if (dirty)
                ConfirmData.Ask("DISCARD CHANGES?", "You have unsaved changes to your profile.", Close, "DISCARD");
            else
                Close();
        }

        private void Close() => editProfilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close));

        private async void OnSaveClicked()
        {
            string newName = view.IF_Name.text.Trim();
            string newDesc = view.IF_Desc.text.Trim();
            if (newName.Length < EditProfileView.NameMinLength)
            {
                ToastData.Error($"Your name must be {EditProfileView.NameMinLength}-{EditProfileView.NameMaxLength} characters.");
                view.IF_Name.ActivateInputField();
                return;
            }

            view.SetSaving(true);
            bool profileSaved = await ProfileClient.UpdateProfileAsync(newName, newDesc);
            if (this == null) return;
            if (!profileSaved)
            {
                view.SetSaving(false);
                ToastData.Error("Couldn't save your profile. Check your connection and try again.");
                return;
            }

            UserSession.UpdateUsername(newName);

            bool avatarSaved = true;
            string avatarError = null;
            if (_pendingAvatarBytes != null)
            {
                string url;
                (url, avatarError) = await ProfileClient.UpdateAvatarAsync(_pendingAvatarBytes, _pendingAvatarFileName);
                if (this == null) return;
                avatarSaved = !string.IsNullOrEmpty(url);
                if (avatarSaved)
                {
                    // Ảnh vừa chọn chính là ảnh của URL mới: đưa vào cache để Profile/menu hiện ngay, không nháy ảnh mặc định.
                    AvatarCache.Put(url, _pendingAvatarSprite);
                    AvatarCache.RememberUser(UserSession.UserId, url);
                    UserSession.UpdateAvatarUrl(url);
                }
            }

            _pendingAvatarBytes = null;
            view.SetSaving(false);
            if (avatarSaved) ToastData.Success("Profile updated");
            else ToastData.Error($"Profile saved, but the avatar wasn't updated: {avatarError ?? "upload failed."}");
            Close();
            profileController.LoadProfileAsync();
        }
    }
}
