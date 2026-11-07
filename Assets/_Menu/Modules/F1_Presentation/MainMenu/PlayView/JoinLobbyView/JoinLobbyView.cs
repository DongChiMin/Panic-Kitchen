using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public class JoinLobbyView : BasePanel
    {
        [UnityEngine.Serialization.FormerlySerializedAs("if_id")]
        [SerializeField] private TMP_InputField if_Code;

        [UnityEngine.Serialization.FormerlySerializedAs("btn_join")]
        [SerializeField] private Button         btn_Join;

        [UnityEngine.Serialization.FormerlySerializedAs("btn_back")]
        [SerializeField] private Button         btn_Back;

        [SerializeField] private GameObject friendField;

        public TMP_InputField IF_Code    => if_Code;
        public Button         BTN_Join   => btn_Join;
        public Button         BTN_Back   => btn_Back;
        public GameObject     FriendField => friendField;

        public void SetInteractable(bool value)
        {
            if (btn_Join != null) btn_Join.interactable = value;
            if (if_Code  != null) if_Code.interactable  = value;
        }
    }
}
