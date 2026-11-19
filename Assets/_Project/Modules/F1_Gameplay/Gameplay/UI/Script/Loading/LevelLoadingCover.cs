using System.Collections;
using PanicKitchen.Network.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// Màn che "Loading kitchen" đặt sẵn (active) trong scene Gameplay → hiện ngay từ frame đầu và chỉ mờ đi khi nhân vật
    /// của máy này đã spawn. Server spawn station trước rồi mới spawn nhân vật (sau LevelLoader.IsCurrentLevelReady),
    /// thông điệp NGO đến theo thứ tự nên "đã có nhân vật của mình" ⇒ map + station đã đủ → không còn cảnh map hiện dần.
    /// Mở thẳng scene Gameplay để debug (NetworkManager chưa chạy) thì tắt luôn để còn bấm nút Host/Client.
    /// </summary>
    public sealed class LevelLoadingCover : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private float _maxWaitSeconds = 20f;   // phòng khi spawn lỗi: không che màn vĩnh viễn
        [SerializeField] private float _extraHoldSeconds = 0.35f; // cho visual cục bộ (env, dish, ambient) dựng xong
        [SerializeField] private float _fadeSeconds = 0.35f;

        private void Start()
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening)
            {
                gameObject.SetActive(false);
                return;
            }
            if (_group != null) _group.alpha = 1f;
            StartCoroutine(WaitThenFade());
        }

        private IEnumerator WaitThenFade()
        {
            float deadline = Time.realtimeSinceStartup + _maxWaitSeconds;
            while (!HasOwnCharacter() && Time.realtimeSinceStartup < deadline)
                yield return null;

            float hold = Time.realtimeSinceStartup + _extraHoldSeconds;
            while (Time.realtimeSinceStartup < hold) yield return null;

            // Unscaled: intro có thể đã pause gameplay (timeScale = 0).
            float start = Time.realtimeSinceStartup;
            while (_group != null && _group.alpha > 0f)
            {
                _group.alpha = 1f - Mathf.Clamp01((Time.realtimeSinceStartup - start) / Mathf.Max(0.01f, _fadeSeconds));
                yield return null;
            }
            gameObject.SetActive(false);
        }

        private static bool HasOwnCharacter()
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening) return true; // mất kết nối → đừng che màn
            foreach (var player in FindObjectsByType<PlayerInputNetworkAdapter>(FindObjectsSortMode.None))
                if (player != null && player.IsSpawned && player.IsOwner) return true;
            return false;
        }
    }
}
