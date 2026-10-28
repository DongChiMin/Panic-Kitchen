using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public class LobbyInviteView : BasePanel
    {
        [Header("Mode")]
        [SerializeField] private PlayerItemMode mode = PlayerItemMode.Invite;

        [Header("Scroll Content")]
        [SerializeField] private Transform content;
        [SerializeField] private GameObject playerItemPrefab;

        [Header("Search")]
        [SerializeField] private TMP_InputField if_Search;
        [SerializeField] private Button btn_Search;

        [Header("Navigation")]
        [SerializeField] private Button btn_Exit;


        public PlayerItemMode Mode => mode;
        public Transform Content => content;
        public GameObject PlayerItemPrefab => playerItemPrefab;
        public TMP_InputField IF_Search => if_Search;
        public Button Btn_Search => btn_Search;
        public Button Btn_Exit => btn_Exit;

        public void UseFriendWidget(FriendWidgetView widget)
        {
            if (widget == null) return;
            content = widget.Content;
            if_Search = widget.SearchField;
            btn_Search = widget.SearchButton;
        }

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

                if (content == null)
                    content = FindDescendant("Content");
            }

            if (if_Search == null)
            {
                var s = transform.Find("Panel/SearchField/SearchField");
                if (s != null) if_Search = s.GetComponent<TMP_InputField>();
                if (if_Search == null)
                {
                    var fallback = FindDescendant("SearchField");
                    if (fallback != null) if_Search = fallback.GetComponent<TMP_InputField>();
                }
            }

            if (btn_Search == null)
            {
                var b = transform.Find("Panel/SearchField/Btn_Search");
                if (b != null) btn_Search = b.GetComponent<Button>();
                if (btn_Search == null)
                {
                    var fallback = FindDescendant("Btn_Search");
                    if (fallback != null) btn_Search = fallback.GetComponent<Button>();
                }
            }

            if (btn_Exit == null)
            {
                var e = transform.Find("Panel/Btn_Exit");
                if (e != null) btn_Exit = e.GetComponent<Button>();
            }
        }

        public void ClearPlayerItems()
        {
            if (content == null) return;

            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i);
                if (child.GetComponent<PlayerItemView>() != null)
                    Destroy(child.gameObject);
            }
        }

        private Transform FindDescendant(string objectName)
        {
            foreach (Transform child in transform)
            {
                if (child.name == objectName) return child;
                var nested = FindDescendant(child, objectName);
                if (nested != null) return nested;
            }

            return null;
        }

        private static Transform FindDescendant(Transform parent, string objectName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == objectName) return child;
                var nested = FindDescendant(child, objectName);
                if (nested != null) return nested;
            }

            return null;
        }
    }
}
