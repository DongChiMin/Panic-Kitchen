using UnityEngine;

namespace PanicKitchen.Menu.Presentation
{
    public class PlayerFrameItemView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text txtPlayerName;
        [SerializeField] private UnityEngine.UI.Image imgAvatar;
        [SerializeField] private GameObject activeContainer;
        [SerializeField] private UnityEngine.UI.Button playerButton;

        public UnityEngine.UI.Button PlayerButton => playerButton != null ? playerButton : GetComponent<UnityEngine.UI.Button>();

        public void SetPlayer(string userId, string playerName, string avatarUrl, bool isOccupied, bool isLocalPlayer)
        {
            if (activeContainer != null)
                activeContainer.SetActive(isOccupied);

            if (txtPlayerName != null)
                txtPlayerName.text = playerName ?? string.Empty;

            if (PlayerButton != null)
                PlayerButton.interactable = isLocalPlayer;
        }
    }
}
