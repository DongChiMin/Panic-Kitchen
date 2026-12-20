using DongChiMin.Shared;
using PanicKitchen.Item;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>
    /// Vào tutorial chơi một mình (host offline, không phòng) từ menu chính, hoặc mời tài khoản mới ngay sau lần đăng nhập đầu.
    /// </summary>
    public static class TutorialLauncher
    {
        private static LevelSO FindTutorialLevel()
        {
            var lobby = Object.FindAnyObjectByType<LobbyController>(FindObjectsInactive.Include);
            return lobby != null ? lobby.FindLevel(TutorialPromptData.TutorialLevelId) : null;
        }

        /// <summary>Nút Tutorial ở menu chính.</summary>
        public static void StartFromMenu()
        {
            ConfirmData.Ask("TUTORIAL", "Play the solo tutorial? It only takes a few minutes.", Start, "PLAY", null, positive: true);
        }

        /// <summary>Gọi sau khi đăng nhập/đăng ký thành công; chỉ hỏi khi server báo tài khoản mới và máy này chưa hỏi.</summary>
        public static void OfferToNewAccount(bool isNewAccount)
        {
            if (!isNewAccount || TutorialPromptData.HasBeenPrompted) return;
            TutorialPromptData.MarkPrompted();
            ConfirmData.Ask("WELCOME!", "New to Panic Kitchen? Play a short solo tutorial first. You can skip it any time.", Start, "PLAY TUTORIAL", null, positive: true);
        }

        private static void Start()
        {
            LevelSO level = FindTutorialLevel();
            var network = LobbyNetworkManager.Instance;
            if (level == null || network == null || !network.PrepareSoloTutorial(level) ||
                GameFlowManager.Instance == null || !GameFlowManager.Instance.GoToGameplay())
            {
                network?.Shutdown();
                ToastData.Error("Couldn't start the tutorial. Please try again.");
            }
        }
    }
}
