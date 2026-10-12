using UnityEngine;
using PanicKitchen.Menu.Presentation;
namespace PanicKitchen.Menu.Runtime
{
    public class ProfilePanelController : MonoBehaviour
    {
        [SerializeField] private ProfileView view;
    
        [SerializeField] private GameObject profileViewObj;
        [SerializeField] private GameObject accountViewObj;
        [SerializeField] private GameObject friendViewObj;

        private void OnEnable()
        { }

        private void OnDisable()
        { }

        private void HideAllTabs()
        { }

        private void OnProfileTabClicked()
        { }

        private void OnAccountTabClicked()
        { }

        private void OnFriendTabClicked()
        { }

        private void OnBackClicked()
        { }
    }

}
