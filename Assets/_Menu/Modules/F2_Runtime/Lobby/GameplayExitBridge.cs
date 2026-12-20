using System;
using DongChiMin.Shared;
using PanicKitchen.Menu.Core;
using PanicKitchen.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>
    /// Nối nút "Leave Game" trong gameplay với luồng rời lobby của menu.
    /// Host rời = đóng phòng (client nhận ServerNotification "Disconnected from Host"); client rời = chỉ mình thoát,
    /// phía server báo toast cho những người còn lại (SettingController gameplay).
    /// </summary>
    public static class GameplayExitBridge
    {
        private const string MainMenuScene = "MainMenu_Scene";
        private static bool _leaving;

        // Domain Reload tắt: static sống sót qua các phiên Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _leaving = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() => GameSessionExit.Handler = LeaveAsync;

        private static async System.Threading.Tasks.Task LeaveAsync()
        {
            if (_leaving) return;
            _leaving = true;
            int session = PlaySession.Id;
            GameplayLoadingScreen.BeginMenuLoading("Leaving game…");
            try { await LobbyManager.LeaveLobbyAsync(); }
            catch (Exception exception) { Debug.LogWarning($"[GameplayExitBridge] Rời lobby lỗi: {exception.Message}"); }
            finally
            {
                // Stop giữa chừng: không load scene / đụng timeScale của phiên Play mới.
                if (!PlaySession.IsStale(session))
                {
                    Time.timeScale = 1f; // pause là global, không tự reset khi đổi scene
                    if (Application.isPlaying && SceneManager.GetActiveScene().name != MainMenuScene)
                        SceneManager.LoadSceneAsync(MainMenuScene);
                    _leaving = false;
                }
            }
        }
    }
}
