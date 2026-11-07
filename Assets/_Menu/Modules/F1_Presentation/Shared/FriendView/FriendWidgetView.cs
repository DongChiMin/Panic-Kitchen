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
        [SerializeField] private GameObject searchGroup;
        [SerializeField] private GameObject emptyState;
        [SerializeField] private TMP_Text emptyText;

        public TMP_InputField SearchField => searchField;
        public Button SearchButton => searchButton;
        public Transform Content => content;
        public ScrollRect ScrollView => scrollView;

        /// <summary>Hiện dòng "không có kết quả" (nếu prefab/scene có gán emptyState).</summary>
        public void SetEmpty(bool empty, string message = null)
        {
            if (emptyText != null && !string.IsNullOrEmpty(message)) emptyText.text = message;
            if (emptyState != null) emptyState.SetActive(empty);
        }

        /// <summary>Tab Request không có thanh tìm kiếm: ẩn nhóm search; Vertical Layout Group trên prefab tự kéo danh sách lên.</summary>
        public void SetSearchVisible(bool visible)
        {
            if (searchGroup != null) searchGroup.SetActive(visible);
        }
    }
}
