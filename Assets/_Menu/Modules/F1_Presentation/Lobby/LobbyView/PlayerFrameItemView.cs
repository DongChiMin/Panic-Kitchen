using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public sealed class PlayerFrameItemView : MonoBehaviour
    {
        [SerializeField] private Button playerButton;
        [SerializeField] private Button kickButton;
        [SerializeField] private Image avatarImage;
        [SerializeField] private TMP_Text playerName;
        [SerializeField] private GameObject activeContainer;

        private Sprite defaultAvatar;
        private Sprite runtimeAvatar;
        public string UserId { get; private set; }
        public string AvatarUrl { get; private set; }
        public event Action<string> AvatarRequested;

        public Button PlayerButton => playerButton;
        public Button KickButton => kickButton;

        private void Awake()
        {
            if (playerButton == null)
                playerButton = transform.Find("Btn_PlayerInfo")?.GetComponent<Button>();
            if (kickButton == null)
                kickButton = transform.Find("Btn_Kick")?.GetComponent<Button>();
            if (avatarImage == null && playerButton != null)
                avatarImage = playerButton.GetComponent<Image>();
            if (playerName == null && playerButton != null)
                playerName = playerButton.GetComponentInChildren<TMP_Text>(true);
            if (avatarImage != null)
                defaultAvatar = PanicKitchen.Menu.Data.AvatarDefaults.Sprite != null ? PanicKitchen.Menu.Data.AvatarDefaults.Sprite : avatarImage.sprite;
        }

        public void SetPlayer(string userId, string name, string avatarUrl, bool occupied, bool isLocal, bool isLocalHost, bool isSlotHost)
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

            if (kickButton != null)
                kickButton.gameObject.SetActive(occupied && isLocalHost && !isSlotHost);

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
