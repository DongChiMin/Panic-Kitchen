using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
namespace PanicKitchen.Menu.Runtime
{
    public class LeaderBoardController : MonoBehaviour
    {
        [SerializeField] private LeaderBoardView view;
        [SerializeField] private MenuPanelEvent leaderboardPanelEvent;
        [SerializeField] private Button backButton;
        [Min(1)] public int TOP = 10;
        private int loadVersion;
        private MenuRealtimeData realtimeData;

        private void OnEnable()
        {
            if (view == null) view = GetComponent<LeaderBoardView>();
            realtimeData = MenuRealtimeData.Instance;
            if (realtimeData != null)
                realtimeData.OnPresenceChanged += HandlePresenceChanged;
            var button = view != null ? view.BackBtn : backButton;
            if (button != null) button.onClick.AddListener(OnBackClicked);
            LoadLeaderBoard();
        }

        private void OnDisable()
        {
            loadVersion++;
            if (realtimeData != null)
                realtimeData.OnPresenceChanged -= HandlePresenceChanged;
            realtimeData = null;
            var button = view != null ? view.BackBtn : backButton;
            if (button != null) button.onClick.RemoveListener(OnBackClicked);
        }

        private async void LoadLeaderBoard()
        {
            int version = ++loadVersion;
            var players = await LeaderboardClient.GetTopPlayersAsync(TOP);
            if (this == null || !isActiveAndEnabled || version != loadVersion || players == null || view == null) return;

            view.RefreshLeaderBoard(players);
        }

        private void HandlePresenceChanged(string userId)
        {
            LoadLeaderBoard();
        }

        private void OnBackClicked()
        { 
            leaderboardPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close));
        }
    }

}
