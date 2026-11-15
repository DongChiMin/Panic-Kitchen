using PanicKitchen.Menu.Data;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Runtime
{
    // One loader belongs to one item. A later Bind or disable invalidates earlier downloads.
    // Sprite lấy từ AvatarCache: đã tải rồi thì gán ngay (không nháy ảnh mặc định), và không Destroy (cache giữ).
    internal sealed class ItemAvatarLoader
    {
        private readonly Image _image;
        private readonly Sprite _defaultSprite;
        private int _version;

        public ItemAvatarLoader(Image image)
        {
            _image = image;
            _defaultSprite = AvatarDefaults.Sprite != null ? AvatarDefaults.Sprite : (image != null ? image.sprite : null);
            if (image != null && _defaultSprite != null) { image.sprite = _defaultSprite; image.color = Color.white; image.type = Image.Type.Simple; image.preserveAspect = false; }
        }

        public void Load(string url, string userId = null)
        {
            _version++;
            if (_image == null) return;
            AvatarCache.RememberUser(userId, url);
            if (string.IsNullOrEmpty(url)) { _image.sprite = _defaultSprite; return; }
            if (AvatarCache.TryGet(url, out Sprite cached)) { _image.sprite = cached; return; }
            _image.sprite = _defaultSprite;
            LoadAsync(url, _version);
        }

        public void Cancel()
        {
            // Chỉ huỷ lượt tải đang chờ; giữ ảnh đang hiện để lúc panel đóng/mở lại không nháy ảnh mặc định.
            _version++;
        }

        private async void LoadAsync(string url, int version)
        {
            Sprite sprite = await AvatarCache.GetAsync(url);
            if (sprite == null || version != _version || _image == null) return;
            _image.sprite = sprite;
        }
    }
}
