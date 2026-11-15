using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    /// <summary>
    /// Cache sprite avatar theo URL (và URL theo userId) cho cả phiên chơi: mở/tắt panel không phải tải lại,
    /// nên gán được ảnh thật ngay thay vì nháy ảnh mặc định. Sprite thuộc về cache — nơi dùng KHÔNG được Destroy.
    /// </summary>
    public static class AvatarCache
    {
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Task<Sprite>> Pending = new Dictionary<string, Task<Sprite>>();
        private static readonly Dictionary<string, string> UrlByUser = new Dictionary<string, string>();

        public static bool TryGet(string url, out Sprite sprite)
        {
            sprite = null;
            return !string.IsNullOrEmpty(url) && Sprites.TryGetValue(url, out sprite) && sprite != null;
        }

        /// <summary>Avatar đã biết của một người (từ lần hiển thị trước), để panel profile hiện ngay khi chưa tải xong dữ liệu.</summary>
        public static bool TryGetForUser(string userId, out Sprite sprite)
        {
            sprite = null;
            return !string.IsNullOrEmpty(userId) && UrlByUser.TryGetValue(userId, out string url) && TryGet(url, out sprite);
        }

        public static void RememberUser(string userId, string url)
        {
            if (string.IsNullOrEmpty(userId)) return;
            if (string.IsNullOrEmpty(url)) UrlByUser.Remove(userId);
            else UrlByUser[userId] = url;
        }

        /// <summary>Đưa sẵn ảnh vào cache (vd. ảnh vừa chọn khi đổi avatar) để không phải tải lại từ URL mới.</summary>
        public static void Put(string url, Sprite sprite)
        {
            if (!string.IsNullOrEmpty(url) && sprite != null) Sprites[url] = sprite;
        }

        /// <summary>Lấy sprite theo URL: có sẵn thì trả ngay, đang tải thì dùng chung lượt tải, lỗi trả null.</summary>
        public static Task<Sprite> GetAsync(string url)
        {
            if (string.IsNullOrEmpty(url)) return Task.FromResult<Sprite>(null);
            if (TryGet(url, out Sprite cached)) return Task.FromResult(cached);
            if (Pending.TryGetValue(url, out Task<Sprite> pending)) return pending;

            Task<Sprite> task = DownloadAsync(url);
            Pending[url] = task;
            return task;
        }

        private static async Task<Sprite> DownloadAsync(string url)
        {
            try
            {
                Texture2D texture = await ProfileClient.DownloadAvatarAsync(url);
                if (texture == null) return null;
                Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                sprite.name = "Avatar";
                Sprites[url] = sprite;
                return sprite;
            }
            finally
            {
                Pending.Remove(url);
            }
        }
    }
}
