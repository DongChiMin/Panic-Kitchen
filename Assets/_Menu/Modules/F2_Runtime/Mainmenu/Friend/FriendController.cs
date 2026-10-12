using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class FriendController : MonoBehaviour
    {
        [SerializeField] private FriendView view;
        [SerializeField] private FriendListMode mode = FriendListMode.Other;
        [SerializeField] private PanelController panelController;

        [Header("List Settings")]
        [SerializeField] private Transform friendListParent;
        [SerializeField] private GameObject playerItemPrefab;

        private readonly List<GameObject> _boxes = new();

        public FriendView View => view;
        public FriendListMode Mode { get => mode; set => mode = value; }

        private void Awake()
        {
            var parentBtn = transform.parent != null ? transform.parent.GetComponentInParent<Button>() : null;
            if (parentBtn != null && parentBtn.gameObject != gameObject)
            {
                transform.SetParent(parentBtn.transform.parent, true);
            }

            if (view == null) view = GetComponent<FriendView>();
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        { 
            if (view != null && view.BTN_Back != null)
            {
                view.BTN_Back.onClick.RemoveListener(Exit);
                view.BTN_Back.onClick.AddListener(Exit);
            }

            Button addFriendBtn = (view != null && view.BTN_AddFriend != null)
                ? view.BTN_AddFriend
                : transform.Find("Btn_AddFriend")?.GetComponent<Button>();

            if (addFriendBtn != null)
            {
                addFriendBtn.onClick.RemoveListener(OnOpenAddFriendClicked);
                addFriendBtn.onClick.AddListener(OnOpenAddFriendClicked);
            }

            ResetToDefault();
        }

        private void OnDisable()
        { 
            if (view != null && view.BTN_Back != null)
            {
                view.BTN_Back.onClick.RemoveListener(Exit);
            }

            Button addFriendBtn = (view != null && view.BTN_AddFriend != null)
                ? view.BTN_AddFriend
                : transform.Find("Btn_AddFriend")?.GetComponent<Button>();

            if (addFriendBtn != null)
            {
                addFriendBtn.onClick.RemoveListener(OnOpenAddFriendClicked);
            }

            var addFriendCtrl = GetComponentInChildren<AddFriendController>(true);
            if (addFriendCtrl != null)
            {
                addFriendCtrl.OnBack -= ResetToDefault;
            }
        }

        public void ResetToDefault()
        {
            var addFriendCtrl = GetComponentInChildren<AddFriendController>(true);
            if (addFriendCtrl != null)
            {
                addFriendCtrl.gameObject.SetActive(false);
            }
            LoadFriendsAsync();
        }

        public void Exit()
        {
            var addFriendCtrl = GetComponentInChildren<AddFriendController>(true);
            if (addFriendCtrl != null)
            {
                addFriendCtrl.gameObject.SetActive(false);
            }
            gameObject.SetActive(false);
        }

        private void OnOpenAddFriendClicked()
        {
            Button addFriendBtn = (view != null && view.BTN_AddFriend != null)
                ? view.BTN_AddFriend
                : transform.Find("Btn_AddFriend")?.GetComponent<Button>();

            var addFriendCtrl = GetComponentInChildren<AddFriendController>(true);
            if (addFriendCtrl != null)
            {
                addFriendCtrl.OnBack -= ResetToDefault;
                addFriendCtrl.OnBack += ResetToDefault;
                addFriendCtrl.gameObject.SetActive(true);
                addFriendCtrl.transform.SetAsLastSibling();
                return;
            }

            var panel = transform.Find("AddFriendPanel")
                ?? (addFriendBtn != null ? addFriendBtn.transform.Find("AddFriendPanel") : null);
            if (panel != null)
            {
                panel.gameObject.SetActive(true);
                panel.SetAsLastSibling();
            }
        }

        private int _loadRequestId = 0;

        private async void LoadFriendsAsync()
        {
            int currentReq = ++_loadRequestId;
            ClearList();
            var friends = await FriendClient.GetFriendsAsync();
            if (currentReq != _loadRequestId) return;
            ClearList();
            if (friends != null)
            {
                var seenIds = new HashSet<string>();
                foreach (var f in friends)
                {
                    if (f == null || string.IsNullOrEmpty(f.UserId) || f.UserId == UserSession.UserId) continue;
                    if (!seenIds.Add(f.UserId)) continue;

                    PlayerItemMode itemMode = (mode == FriendListMode.Invite) 
                        ? PlayerItemMode.Invite 
                        : ((f.Relationship == "Friend" || string.IsNullOrEmpty(f.Relationship)) ? PlayerItemMode.Friend : PlayerItemMode.Other);

                    SpawnBox(f, itemMode);
                }
            }
        }

        private void SpawnBox(PlayerSearchResultDto data, PlayerItemMode itemMode)
        {
            Transform parent = friendListParent != null ? friendListParent : (view != null ? view.FriendListParent : null);
            if (playerItemPrefab == null || parent == null)
            {
                Debug.LogWarning("Missing prefab or parent for Friend list");
                return;
            }

            GameObject go = Instantiate(playerItemPrefab, parent);
            
            var controller = go.GetComponent<PlayerItemController>();
            if (controller != null)
            {
                controller.Setup(data, itemMode, panelController);
                controller.OnUnFriendClicked += _ => LoadFriendsAsync();
            }
            else
            {
                var viewScript = go.GetComponent<PlayerItemView>();
                if (viewScript != null)
                {
                    viewScript.Bind(data, itemMode);
                }
            }

            _boxes.Add(go);
        }

        private void ClearList()
        {
            foreach (var box in _boxes)
            {
                if (box != null) Destroy(box);
            }
            _boxes.Clear();

            Transform parent = friendListParent != null ? friendListParent : (view != null ? view.FriendListParent : null);
            if (parent != null)
            {
                for (int i = parent.childCount - 1; i >= 0; i--)
                {
                    var child = parent.GetChild(i);
                    if (child != null && child.GetComponent<PlayerItemView>() != null)
                    {
                        Destroy(child.gameObject);
                    }
                }
            }
        }
    }
}

