using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class FriendWidgetController : MonoBehaviour
    {
        [SerializeField] private FriendWidgetView view;
        [SerializeField] private FriendListController friendList;
        [SerializeField] private AddFriendController addFriend;
        [SerializeField] private FriendRequestController requests;
        [SerializeField] private FriendWidgetMode mode = FriendWidgetMode.FriendList;

        public FriendWidgetMode Mode => mode;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnValidate() => ResolveReferences();

        private void ResolveReferences()
        {
            if (view == null) view = GetComponent<FriendWidgetView>();
            if (friendList == null) friendList = GetComponent<FriendListController>();
            if (addFriend == null) addFriend = GetComponent<AddFriendController>();
            if (requests == null) requests = GetComponent<FriendRequestController>();
        }

        private void OnEnable() => SetMode(mode);

        private void OnDisable() => CurrentController()?.Hide();

        public void SetMode(FriendWidgetMode next)
        {
            CurrentController()?.Hide();
            mode = next;

            var current = CurrentController();
            current?.Show();
            view?.SetSearchVisible(next != FriendWidgetMode.Request);
            if (view != null && view.SearchField != null)
                view.SearchField.SetTextWithoutNotify(current?.Query ?? "");
            if (view != null && view.ScrollView != null)
                view.ScrollView.verticalNormalizedPosition = 1f;
        }

        public void Search(string query) => CurrentController()?.Search(query);

        public void Refresh(FriendWidgetMode target) => ControllerFor(target)?.Refresh();

        private FriendWidgetItemsController CurrentController() => ControllerFor(mode);

        private FriendWidgetItemsController ControllerFor(FriendWidgetMode target) => target switch
        {
            FriendWidgetMode.AddFriend => addFriend,
            FriendWidgetMode.Request => requests,
            _ => friendList
        };
    }
}
