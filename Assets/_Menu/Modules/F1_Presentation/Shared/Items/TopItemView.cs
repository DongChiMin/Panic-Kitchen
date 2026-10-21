using UnityEngine;
using TMPro;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Presentation
{
    public class TopItemView : MonoBehaviour
    {
        [Header("Info")] 
        [SerializeField] private TMP_Text txt_top;
        [SerializeField] private TMP_Text txt_playerName;
        [SerializeField] private TMP_Text txt_maxLv;
        [SerializeField] private TMP_Text txt_totalStar;
        
        [Header("Button")]
        [SerializeField] private Button btn_info;
        
        public TopPlayerDTO Data { get; private set; }
        public TMP_Text TXT_Top => txt_top;
        public TMP_Text TXT_PlayerName => txt_playerName;
        public TMP_Text TXT_MaxLv => txt_maxLv;
        public TMP_Text TXT_TotalStar => txt_totalStar;
        
        public Button BTN_info => btn_info;

        public void Bind(TopPlayerDTO data)
        {
            Data = data;
            if (txt_top == null || txt_playerName == null || txt_maxLv == null || txt_totalStar == null)
            {
                foreach (var text in GetComponentsInChildren<TMP_Text>(true))
                {
                    switch (text.gameObject.name)
                    {
                        case "TOP": txt_top = text; break;
                        case "PlayerName": txt_playerName = text; break;
                        case "MaxLV": txt_maxLv = text; break;
                        case "TotalStar": txt_totalStar = text; break;
                    }
                }
            }
            if (btn_info == null)
            {
                foreach (var button in GetComponentsInChildren<Button>(true))
                    if (button.gameObject.name == "Btn_CheckProfile") btn_info = button;
            }

            if (txt_top != null) txt_top.text = $"#{data.Rank}";
            if (txt_playerName != null) txt_playerName.text = data.FullName;
            if (txt_maxLv != null) txt_maxLv.text = data.MaxStage.ToString();
            if (txt_totalStar != null) txt_totalStar.text = data.TotalStars.ToString();
        }
    }
}
