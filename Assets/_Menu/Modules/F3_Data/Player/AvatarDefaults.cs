using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    /// <summary>Avatar mặc định cho tài khoản chưa có ảnh (Resources/UI/DefaultAvatar).</summary>
    public static class AvatarDefaults
    {
        private const string ResourcePath = "UI/DefaultAvatar";
        private static Sprite _sprite;

        public static Sprite Sprite
        {
            get
            {
                if (_sprite == null) _sprite = Resources.Load<Sprite>(ResourcePath);
                return _sprite;
            }
        }

        /// <summary>Gán avatar mặc định lên image (luôn hiển thị, không ẩn).</summary>
        public static void Apply(UnityEngine.UI.Image image)
        {
            if (image == null) return;
            image.sprite = Sprite;
            image.color = Color.white;
            image.enabled = true;
        }
    }
}
