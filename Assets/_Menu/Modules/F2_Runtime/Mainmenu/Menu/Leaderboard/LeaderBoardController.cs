using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Threading.Tasks;
using System.Collections.Generic;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
namespace PanicKitchen.Menu.Runtime
{
    public class LeaderBoardController : MonoBehaviour
    {
        [SerializeField] private LeaderBoardView view;
        [SerializeField] private MenuPanelEvent leaderboardPanelEvent;
        [SerializeField] private MenuPanelEvent profilePanelEvent;
        [SerializeField] private Button backButton;
        [Min(1)] public int TOP = 10;
        private int loadVersion;
        private MenuRealtimeData realtimeData;
        private readonly ItemAvatarLoader[] podiumLoaders = new ItemAvatarLoader[3];
        private readonly UnityAction[] podiumActions = new UnityAction[3];

        private void OnEnable()
        {
            if (view == null) view = GetComponent<LeaderBoardView>();
            realtimeData = MenuRealtimeData.Instance;
            if (realtimeData != null)
                realtimeData.OnPresenceChanged += HandlePresenceChanged;
            var button = view != null ? view.BackBtn : backButton;
            if (button != null) button.onClick.AddListener(OnBackClicked);
            LoadLeaderBoard(showLoading: true);
        }

        private void OnDisable()
        {
            loadVersion++;
            if (realtimeData != null)
                realtimeData.OnPresenceChanged -= HandlePresenceChanged;
            realtimeData = null;
            var button = view != null ? view.BackBtn : backButton;
            if (button != null) button.onClick.RemoveListener(OnBackClicked);
            ClearPodium();
        }

        private async void LoadLeaderBoard(bool showLoading = false)
        {
            int version = ++loadVersion;
            if (showLoading) view?.SetLoadStatus("Loading leaderboard…");
            Task<List<TopPlayerDTO>> topTask = LeaderboardClient.GetTopPlayersAsync(TOP);
            Task<TopPlayerDTO> myRankTask = LeaderboardClient.GetMyRankAsync();
            await Task.WhenAll(topTask, myRankTask);
            var players = topTask.Result;
            if (this == null || !isActiveAndEnabled || version != loadVersion || view == null) return;
            if (players == null)
            {
                view.SetLoadStatus("Couldn't load the leaderboard.");
                return;
            }

            view.SetLoadStatus(players.Count == 0 ? "No rankings yet." : string.Empty);
            view.RefreshLeaderBoard(players, myRankTask.Result);
            RefreshPodium(players);
        }

        private void RefreshPodium(List<TopPlayerDTO> players)
        {
            ClearPodium();
            for (int rank = 1; rank <= 3; rank++)
            {
                var button = view.GetPodiumButton(rank);
                if (button == null) continue;
                var player = players.Find(entry => entry.Rank == rank);
                button.gameObject.SetActive(player != null);
                if (player == null) continue;

                int index = rank - 1;
                Image avatarImage = null;
                foreach (var image in button.GetComponentsInChildren<Image>(true))
                    if (image.gameObject.name == "Avatar") { avatarImage = image; break; }
                podiumLoaders[index] ??= new ItemAvatarLoader(avatarImage != null ? avatarImage : button.image);
                podiumLoaders[index].Load(player.AvatarUrl, player.UserId);
                foreach (var label in button.GetComponentsInChildren<TMPro.TMP_Text>(true))
                    if (label.gameObject.name == "PlayerName") label.text = player.FullName;
                string userId = player.UserId;
                podiumActions[index] = () =>
                {
                    if (profilePanelEvent != null && !string.IsNullOrEmpty(userId))
                        profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open, targetUserId: userId));
                };
                button.onClick.AddListener(podiumActions[index]);
            }
        }

        private void ClearPodium()
        {
            for (int rank = 1; rank <= 3; rank++)
            {
                var button = view != null ? view.GetPodiumButton(rank) : null;
                if (button != null && podiumActions[rank - 1] != null)
                    button.onClick.RemoveListener(podiumActions[rank - 1]);
                podiumActions[rank - 1] = null;
                podiumLoaders[rank - 1]?.Cancel();
            }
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
