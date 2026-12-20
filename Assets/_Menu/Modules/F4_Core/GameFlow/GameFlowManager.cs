using UnityEngine;
using PanicKitchen.Core;
using UnityEngine.SceneManagement;
using PanicKitchen.Menu.Data;
namespace PanicKitchen.Menu.Core
{
    public sealed class GameFlowManager : Singleton<GameFlowManager>
    {
        [Header("Scene Names")]
        [SerializeField] private string mainMenuScene = "MainMenu_Scene";
        [SerializeField] private string gameplayScene = "Gameplay";

        [Header("Characters")]
        [Tooltip("Kéo thả các file PlayerData (ScriptableObject) vào đây")]
        [SerializeField] private PlayerData[] availableCharacters;

        public PlayerData[] AvailableCharacters => availableCharacters;

        public string GetCharacterName(int index)
        {
            if (availableCharacters != null && index >= 0 && index < availableCharacters.Length)
            {
                if (availableCharacters[index] != null && !string.IsNullOrEmpty(availableCharacters[index].CharacterName))
                    return availableCharacters[index].CharacterName;
            }
            return $"Chef {index + 1}";
        }

        public void GoToMainMenu()  => SceneManager.LoadScene(mainMenuScene);

        /// <summary>Load không chặn frame (intro vẫn animate spinner trong lúc load).</summary>
        public void GoToMainMenuAsync() => SceneManager.LoadSceneAsync(mainMenuScene);

        public bool GoToGameplay()
        {
            if (Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer)
            {
                // Host dùng Netcode SceneManager → tự động kéo tất cả client chuyển scene theo
                return Unity.Netcode.NetworkManager.Singleton.SceneManager.LoadScene(gameplayScene, LoadSceneMode.Single)
                       == Unity.Netcode.SceneEventProgressStatus.Started;
            }
            else if (Unity.Netcode.NetworkManager.Singleton == null || !Unity.Netcode.NetworkManager.Singleton.IsConnectedClient)
            {
                SceneManager.LoadScene(gameplayScene);
                return true;
            }
            // Client đang kết nối: Netcode tự chuyển scene, không làm gì thêm
            return false;
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
