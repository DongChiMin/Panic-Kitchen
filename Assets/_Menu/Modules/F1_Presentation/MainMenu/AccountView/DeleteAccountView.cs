using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace PanicKitchen.Menu.Presentation
{
    public class DeleteAccountView : BasePanel
    {
        [Header("View")]
        [SerializeField] private TMP_InputField if_comfirmtext;

        [Header("Button")]
        [SerializeField] private Button btn_comfirm;
        [SerializeField] private Button btn_back;

        public TMP_InputField IF_ComfirmText => if_comfirmtext;
        public Button BTN_Comfirm => btn_comfirm;
        public Button BTN_Back => btn_back;

        public override void Show()
        {
            ClearFields();
            base.Show();
        }

        public void ClearFields()
        {
            if (if_comfirmtext != null) if_comfirmtext.text = null;
        }
    }

}
