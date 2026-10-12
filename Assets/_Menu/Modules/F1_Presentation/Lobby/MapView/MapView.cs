using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace PanicKitchen.Menu.Presentation
{
    public class MapView : MonoBehaviour
    {
        [Header("Map Selection")]
        [SerializeField] private Button[]   mapButtons;
        [SerializeField] private TMP_Text   selectedMapNameText;

        [Header("Confirm")]
        [SerializeField] private Button     confirmBtn;
        [SerializeField] private Button     backBtn;

        public Button   ConfirmBtn          => confirmBtn;
        public Button   BackBtn             => backBtn;
        public Button[] MapButtons          => mapButtons;
        public TMP_Text SelectedMapNameText => selectedMapNameText;

        public void SetSelectedMapName(string mapName)
        {
            if (selectedMapNameText != null)
                selectedMapNameText.text = mapName;
        }
    }

}
