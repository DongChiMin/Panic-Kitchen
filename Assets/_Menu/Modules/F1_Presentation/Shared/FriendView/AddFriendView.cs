using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace PanicKitchen.Menu.Presentation
{
    public class AddFriendView : MonoBehaviour
    {
        [Header("View")]
        [SerializeField] private TMP_InputField if_searchbar;
        [SerializeField] private Transform searchResultParent;
        [SerializeField] private GameObject playerItemPrefab;

        [Header("Button")]
        [SerializeField] private Button btn_search;
        [SerializeField] private Button btn_back2FriendList;

        public TMP_InputField IF_SearchBar => if_searchbar;
        public Transform SearchResultParent => searchResultParent;
        public GameObject PlayerItemPrefab => playerItemPrefab;
        public Button BTN_Search => btn_search;
        public Button BTN_Back2FL => btn_back2FriendList;

        public void ClearSearchResults()
        {
            if (searchResultParent == null) return;

            for (int i = searchResultParent.childCount - 1; i >= 0; i--)
            {
                var child = searchResultParent.GetChild(i);
                if (child.GetComponent<PlayerItemView>() != null)
                    Destroy(child.gameObject);
            }
        }
    }
}
