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
        [SerializeField] private string lobbyScene    = "Lobby_Scene";
        [SerializeField] private string gameplayScene = "Gameplay";

        [Header("Characters")]
        [Tooltip("Kéo thả các file PlayerData (ScriptableObject) vào đây")]
        [SerializeField] private PlayerData[] availableCharacters;

        public PlayerData[] AvailableCharacters => availableCharacters;

        public static int CharacterCount => Instance != null && Instance.availableCharacters != null
            && Instance.availableCharacters.Length > 0 ? Instance.availableCharacters.Length : 4;

        public static Color GetCharacterColor(int index)
        {
            switch (index % 4)
            {
                case 0: return new Color(0.85f, 0.25f, 0.25f);
                case 1: return new Color(0.25f, 0.45f, 0.9f);
                case 2: return new Color(0.3f, 0.8f, 0.4f);
                default: return new Color(1f, 0.75f, 0.2f);
            }
        }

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
        public void GoToLobby()     => SceneManager.LoadScene(lobbyScene);

        public void GoToGameplay()
        {
            if (PanicKitchen.Menu.Data.LobbyData.Instance != null &&
                !string.IsNullOrEmpty(PanicKitchen.Menu.Data.LobbyData.Instance.SelectedMap))
            {
                DongChiMin.Shared.GameplaySessionData.SetSelectedLevel(
                    PanicKitchen.Menu.Data.LobbyData.Instance.SelectedMap);
            }

            if (Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer)
            {
                // Host dùng Netcode SceneManager → tự động kéo tất cả client chuyển scene theo
                Unity.Netcode.NetworkManager.Singleton.SceneManager.LoadScene(gameplayScene, LoadSceneMode.Single);
            }
            else if (Unity.Netcode.NetworkManager.Singleton == null || !Unity.Netcode.NetworkManager.Singleton.IsConnectedClient)
            {
                SceneManager.LoadScene(gameplayScene);
            }
            // Client đang kết nối: Netcode tự chuyển scene, không làm gì thêm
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
