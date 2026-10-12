using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public class LobbyInviteView : MonoBehaviour
    {
        [Header("Mode")]
        [SerializeField] private PlayerItemMode mode = PlayerItemMode.Invite;

        [Header("Scroll Content")]
        [SerializeField] private Transform content;

        [Header("Search")]
        [SerializeField] private TMP_InputField if_Search;
        [SerializeField] private Button btn_Search;

        [Header("Navigation")]
        [SerializeField] private Button btn_Exit;

        public PlayerItemMode Mode => mode;
        public Transform Content => content;
        public TMP_InputField IF_Search => if_Search;
        public Button Btn_Search => btn_Search;
        public Button Btn_Exit => btn_Exit;

        private void Awake()
        {
            if (content == null)
            {
                var s = transform.Find("Panel/SearchField/SearchScrollView/Viewport/Content");
                if (s != null) content = s;
                else
                {
                    var f = transform.Find("Panel/FriendField/FriendPanel/FriendScrollView/Viewport/Content");
                    if (f != null) content = f;
                }
            }

            if (if_Search == null)
            {
                var s = transform.Find("Panel/SearchField/SearchField");
                if (s != null) if_Search = s.GetComponent<TMP_InputField>();
            }

            if (btn_Search == null)
            {
                var b = transform.Find("Panel/SearchField/Btn_Search");
                if (b != null) btn_Search = b.GetComponent<Button>();
            }

            if (btn_Exit == null)
            {
                var e = transform.Find("Panel/Btn_Exit");
                if (e != null) btn_Exit = e.GetComponent<Button>();
            }
        }
    }
}
