using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public sealed class PlayerFrameItemView : MonoBehaviour
    {
        [SerializeField] private Button playerButton;
        [Header("Action menu (hiện khi host bấm vào avatar)")]
        [SerializeField] private GameObject actionMenu;
        [SerializeField] private Button infoButton;
        [SerializeField] private Button kickButton;
        [SerializeField] private Image avatarImage;
        [SerializeField] private TMP_Text playerName;
        [SerializeField] private GameObject activeContainer;

        [Header("Joining (đã đồng ý cho người chơi vào, chờ họ vào phòng)")]
        [SerializeField] private GameObject joiningOverlay;
        [SerializeField] private RectTransform joiningSpinner;

        [Header("Ready highlight")]
        [SerializeField] private Image cardBackground;
        [SerializeField] private Color normalCardColor = Color.white;
        [SerializeField] private Color readyCardColor = new Color(0.82f, 0.96f, 0.72f);

        [Header("Status badge")]
        [SerializeField] private GameObject statusBadge;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private Color hostColor = new Color(0.85f, 0.55f, 0.05f);
        [SerializeField] private Color readyColor = new Color(0.25f, 0.65f, 0.15f);
        [SerializeField] private Color waitingColor = new Color(0.5f, 0.4f, 0.3f);

        private Sprite defaultAvatar;
        private Sprite runtimeAvatar;
        public string UserId { get; private set; }
        public string AvatarUrl { get; private set; }
        public event Action<string> AvatarRequested;

        public Button PlayerButton => playerButton;
        public Button KickButton => kickButton;
        public Button InfoButton => infoButton;
        public bool CanKick { get; private set; }
        public string PlayerName => playerName != null ? playerName.text : string.Empty;

        /// <summary>Slot trống đang chờ người chơi đã được host đồng ý: hiện loading và chặn click mời vào slot này.</summary>
        public void SetJoining(bool joining)
        {
            if (joiningOverlay == null) return;
            if (joiningOverlay.activeSelf == joining) return;
            joiningOverlay.SetActive(joining);
            if (joiningSpinner == null) return;
            DOTween.Kill(joiningSpinner);
            if (joining)
            {
                joiningSpinner.localRotation = Quaternion.identity;
                joiningSpinner.DOLocalRotate(new Vector3(0f, 0f, -360f), 1.2f, RotateMode.FastBeyond360)
                    .SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true).SetTarget(joiningSpinner).SetLink(gameObject);
            }
        }

        public void ToggleMenu() { if (actionMenu != null) actionMenu.SetActive(!actionMenu.activeSelf); }
        public void CloseMenu() { if (actionMenu != null) actionMenu.SetActive(false); }

        private void Awake()
        {
            if (playerButton == null)
                playerButton = transform.Find("Btn_PlayerInfo")?.GetComponent<Button>();
            // Bấm vào phần nền menu (ngoài 2 nút) để đóng.
            if (actionMenu != null && actionMenu.TryGetComponent(out Button closeButton))
                closeButton.onClick.AddListener(CloseMenu);
            if (avatarImage == null && playerButton != null)
                avatarImage = playerButton.GetComponent<Image>();
            if (playerName == null && playerButton != null)
                playerName = playerButton.GetComponentInChildren<TMP_Text>(true);
            if (avatarImage != null)
                defaultAvatar = PanicKitchen.Menu.Data.AvatarDefaults.Sprite != null ? PanicKitchen.Menu.Data.AvatarDefaults.Sprite : avatarImage.sprite;
        }

        public void SetPlayer(string userId, string name, string avatarUrl, bool occupied, bool isLocal, bool isLocalHost, bool isSlotHost, bool isReady = false)
        {
            UserId = userId;
            AvatarUrl = avatarUrl;

            if (activeContainer != null)
                activeContainer.SetActive(occupied);
            if (playerButton != null)
            {
                playerButton.gameObject.SetActive(occupied);
                playerButton.interactable = occupied;
            }

            CanKick = occupied && isLocalHost && !isSlotHost;
            CloseMenu();

            bool showReady = occupied && isReady && !isSlotHost;
            if (cardBackground != null) cardBackground.color = showReady ? readyCardColor : normalCardColor;

            if (statusBadge != null)
            {
                statusBadge.SetActive(occupied);
                if (statusLabel != null)
                {
                    statusLabel.color = isSlotHost ? hostColor : isReady ? readyColor : waitingColor;
                    statusLabel.text = isSlotHost ? "Host" : isReady ? "Ready" : "Waiting...";
                }
            }

            if (playerName != null)
            {
                playerName.text = name;
                playerName.color = isLocal ? new Color(0.80f, 0.30f, 0.08f) : new Color(0.36f, 0.22f, 0.11f);
            }

            if (occupied && !string.IsNullOrEmpty(avatarUrl))
                AvatarRequested?.Invoke(avatarUrl);
            else
                SetAvatar(null);
        }

        public void SetAvatar(Sprite avatar)
        {
            if (avatarImage == null) return;
            if (runtimeAvatar != null && runtimeAvatar != avatar)
                Destroy(runtimeAvatar);
            runtimeAvatar = avatar;
            avatarImage.sprite = avatar != null ? avatar : defaultAvatar;
            avatarImage.enabled = true;
        }
    }
}
