using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class FriendWidgetUIController : MonoBehaviour
    {
        [SerializeField] private FriendWidgetView view;
        [SerializeField] private FriendWidgetController controller;

        private void Awake()
        {
            if (view == null) view = GetComponent<FriendWidgetView>();
            if (controller == null) controller = GetComponent<FriendWidgetController>();
        }

        private void OnEnable()
        {
            view.SearchButton?.onClick.AddListener(Search);
            view.SearchField?.onSubmit.AddListener(Submit);
        }

        private void OnDisable()
        {
            view.SearchButton?.onClick.RemoveListener(Search);
            view.SearchField?.onSubmit.RemoveListener(Submit);
        }

        private void Search() => controller?.Search(view.SearchField?.text);
        private void Submit(string _) => Search();
    }
}
