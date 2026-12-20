using PanicKitchen.Feel;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PanicKitchen.Menu.Core
{
    /// <summary>
    /// Chọn nhạc nền theo ngữ cảnh (<see cref="MusicCue"/>): MainMenu_Scene → Menu, Gameplay → chờ hết đếm ngược,
    /// còn Lobby/Summary do controller tương ứng gọi <see cref="MusicEvents.Request"/>. Phát qua AudioManager.
    /// Cue không có clip trong UiSfxLibrary = dừng nhạc.
    /// </summary>
    public sealed class MusicDirector : MonoBehaviour
    {
        private const string MainMenuScene = "MainMenu_Scene";
        private const string GameplayScene = "Gameplay";

        private UiSfxLibrary _library;
        private MusicCue? _current;

        public void Init(UiSfxLibrary library)
        {
            _library = library;
            HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnEnable()
        {
            MusicEvents.Requested += Request;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            MusicEvents.Requested -= Request;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == MainMenuScene) Request(MusicCue.Menu);
            else if (scene.name == GameplayScene)
            {
                _current = null;
                if (AudioManager.Instance != null) AudioManager.Instance.StopMusic();
            }
        }

        private void Request(MusicCue cue)
        {
            if (_library == null || _current == cue) return;
            _current = cue;

            AudioManager manager = AudioManager.Instance;
            if (manager == null) return;

            MusicEntry entry = _library.GetMusic(cue);
            if (entry == null || entry.clips == null || entry.clips.Length == 0)
            {
                manager.StopMusic();
                return;
            }

            AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
            // Cue mới dùng đúng bài đang phát (vd Menu ↔ Lobby dùng chung) → để nhạc chạy tiếp, không phát lại từ đầu
            if (entry.loopClip == null && manager.CurrentMusicClip == clip) return;
            manager.PlayMusic(clip, entry.loop, entry.volume, entry.loopClip);
        }
    }
}
