using DongChiMin.Shared; // BaseUIEffect, ToastData
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// "Select Level" (chỉ host mở được) dùng ở cả màn tổng kết lẫn menu tạm dừng.
    ///  - Host: bấm nút → <see cref="SelectRequested"/> (panel chọn level dùng chung prefab với lobby, thuộc khu _Menu, tự mở)
    ///    → chọn + Confirm → màn chờ các client đồng ý (Cancel để hủy) → tự chuyển level.
    ///  - Client: hiện popup Đồng ý / Từ chối khi host đề xuất.
    /// Mọi thứ hiển thị là prefab; script chỉ bật/tắt view và nối nút với <see cref="LevelChangeController"/>.
    /// </summary>
    public class LevelChangePanelUI : MonoBehaviour
    {
        /// <summary>Host bấm Select Level: panel chọn level (khu _Menu) lắng nghe để tự mở.</summary>
        public static event System.Action SelectRequested;

        [Header("Buttons mở panel (chỉ hiện với host)")]
        [SerializeField] private Button[] _openButtons;

        [Header("Gốc hiển thị của panel (ẩn mặc định)")]
        [SerializeField] private GameObject _content;

        [Header("Waiting view (host)")]
        [SerializeField] private GameObject _waitingView;
        [SerializeField] private TMP_Text _waitingText;
        [SerializeField] private Button _waitingCancelButton;

        [Header("Vote view (client)")]
        [SerializeField] private GameObject _voteView;
        [SerializeField] private TMP_Text _voteText;
        [SerializeField] private Button _acceptButton;
        [SerializeField] private Button _declineButton;

        private LevelChangeController _controller;
        private bool? _isHost; // null = chưa áp dụng lần nào → lần đầu luôn ẩn/hiện đúng (client phải bị ẩn nút ngay)

        private static bool IsHostNow => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

        private void OnEnable()
        {
            foreach (Button b in _openButtons) if (b != null) b.onClick.AddListener(Open);
            _waitingCancelButton.onClick.AddListener(CancelProposal);
            _acceptButton.onClick.AddListener(Accept);
            _declineButton.onClick.AddListener(Decline);
            Hide();
        }

        private void OnDisable()
        {
            foreach (Button b in _openButtons) if (b != null) b.onClick.RemoveListener(Open);
            _waitingCancelButton.onClick.RemoveListener(CancelProposal);
            _acceptButton.onClick.RemoveListener(Accept);
            _declineButton.onClick.RemoveListener(Decline);
            Unbind();
        }

        private void Update()
        {
            // Controller là NetworkBehaviour trong scene nên có thể xuất hiện sau panel (và đổi khi nạp lại scene).
            if (LevelChangeController.Instance != _controller) Bind(LevelChangeController.Instance);

            // Tutorial một mình không có level để chọn: ẩn Select Level.
            bool host = IsHostNow && !DongChiMin.Shared.GameplaySessionData.IsSolo;
            if (host != _isHost)
            {
                _isHost = host;
                foreach (Button b in _openButtons) if (b != null) b.gameObject.SetActive(host);
            }
        }

        private void Bind(LevelChangeController controller)
        {
            Unbind();
            _controller = controller;
            if (_controller == null) return;
            _controller.ProposalReceived += HandleProposalReceived;
            _controller.VoteProgressChanged += HandleVoteProgress;
            _controller.ProposalCancelled += HandleProposalCancelled;
        }

        private void Unbind()
        {
            if (_controller == null) return;
            _controller.ProposalReceived -= HandleProposalReceived;
            _controller.VoteProgressChanged -= HandleVoteProgress;
            _controller.ProposalCancelled -= HandleProposalCancelled;
            _controller = null;
        }

        // ===== Host =====

        private void Open()
        {
            if (!IsHostNow || _controller == null || DongChiMin.Shared.GameplaySessionData.IsSolo) return;
            SelectRequested?.Invoke();
        }

        /// <summary>Panel chọn level gọi sau khi gửi đề xuất: hiện màn chờ client đồng ý.</summary>
        public static void NotifyProposalSent()
        {
            foreach (LevelChangePanelUI panel in FindObjectsByType<LevelChangePanelUI>(FindObjectsSortMode.None))
                panel.ShowWaiting();
        }

        private void ShowWaiting()
        {
            if (_controller == null || !_controller.HasPendingProposal) return;
            _waitingText.text = "Waiting for players to agree...";
            ShowView(_waitingView);
            _content.SetActive(true);
            _content.transform.SetAsLastSibling();
        }

        private void CancelProposal()
        {
            if (_controller != null) _controller.Host_Cancel();
            Hide();
        }

        private void HandleVoteProgress(int accepted, int total)
        {
            if (_waitingText != null) _waitingText.text = $"Waiting for players to agree... {accepted}/{total}";
        }

        // ===== Client =====

        private void HandleProposalReceived(LevelSO level)
        {
            string levelName = string.IsNullOrWhiteSpace(level.levelName) ? level.name : level.levelName;
            _voteText.text = $"The host wants to switch to\n<b>{levelName}</b>.\nDo you agree?";
            _acceptButton.interactable = true;
            _declineButton.interactable = true;
            ShowView(_voteView);
            _content.SetActive(true);
            _content.transform.SetAsLastSibling();
        }

        private void Accept()
        {
            if (_controller == null) return;
            _controller.Respond(true);
            _voteText.text = "Waiting for other players...";
            _acceptButton.interactable = false;
            _declineButton.interactable = false;
        }

        private void Decline()
        {
            if (_controller != null) _controller.Respond(false);
            Hide();
        }

        // ===== Chung =====

        private void HandleProposalCancelled(string reason)
        {
            Hide();
            if (!string.IsNullOrEmpty(reason)) ToastData.Show(reason);
        }

        private void Hide()
        {
            _content.SetActive(false);
            ShowView(null);
        }

        private void ShowView(GameObject view)
        {
            _waitingView.SetActive(view == _waitingView);
            _voteView.SetActive(view == _voteView);

            // Cùng hiệu ứng mở panel với các panel khác (FadeSlideEffect đặt sẵn trên prefab).
            if (view != null) view.GetComponentInChildren<BaseUIEffect>(true)?.Show();
        }
    }
}
