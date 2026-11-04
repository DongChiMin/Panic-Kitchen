using PanicKitchen.Menu.Data;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Runtime
{
    // One loader belongs to one item. A later Bind or disable invalidates earlier downloads.
    internal sealed class ItemAvatarLoader
    {
        private readonly Image _image;
        private readonly Sprite _defaultSprite;
        private Sprite _loadedSprite;
        private Texture2D _loadedTexture;
        private int _version;

        public ItemAvatarLoader(Image image)
        {
            _image = image;
            _defaultSprite = AvatarDefaults.Sprite != null ? AvatarDefaults.Sprite : (image != null ? image.sprite : null);
            if (image != null && _defaultSprite != null) { image.sprite = _defaultSprite; image.color = Color.white; image.type = Image.Type.Simple; image.preserveAspect = false; }
        }

        public void Load(string url)
        {
            Cancel();
            if (_image == null || string.IsNullOrEmpty(url)) return;
            LoadAsync(url, _version);
        }

        public void Cancel()
        {
            _version++;
            if (_image != null) _image.sprite = _defaultSprite;
            if (_loadedSprite != null) Object.Destroy(_loadedSprite);
            if (_loadedTexture != null) Object.Destroy(_loadedTexture);
            _loadedSprite = null;
            _loadedTexture = null;
        }

        private async void LoadAsync(string url, int version)
        {
            Texture2D texture = await ProfileClient.DownloadAvatarAsync(url);
            if (texture == null) return;
            if (version != _version || _image == null)
            {
                Object.Destroy(texture);
                return;
            }

            _loadedTexture = texture;
            _loadedSprite = Sprite.Create(texture,
                new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            _image.sprite = _loadedSprite;
        }
    }
}
