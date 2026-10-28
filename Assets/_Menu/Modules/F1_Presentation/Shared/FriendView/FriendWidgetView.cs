using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public enum FriendWidgetMode { FriendList, AddFriend, Request }

    public sealed class FriendWidgetView : MonoBehaviour
    {
        [SerializeField] private TMP_InputField searchField;
        [SerializeField] private Button searchButton;
        [SerializeField] private Transform content;
        [SerializeField] private ScrollRect scrollView;

        public TMP_InputField SearchField => searchField;
        public Button SearchButton => searchButton;
        public Transform Content => content;
        public ScrollRect ScrollView => scrollView;
    }
}
