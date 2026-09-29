using UnityEngine;

public class ProfilePanelController : MonoBehaviour
{
    [SerializeField] private ProfilePanelView view;
    
    [SerializeField] private GameObject profileViewObj;
    [SerializeField] private GameObject accountViewObj;
    [SerializeField] private GameObject friendViewObj;

    private void OnEnable()
    {
        if (view == null) return;
        view.ProfileTabBtn?.onClick.AddListener(OnProfileTabClicked);
        view.AccountTabBtn?.onClick.AddListener(OnAccountTabClicked);
        view.FriendTabBtn?.onClick.AddListener(OnFriendTabClicked);
        view.BackBtn?.onClick.AddListener(OnBackClicked);

        OnProfileTabClicked();
    }

    private void OnDisable()
    {
        if (view == null) return;
        view.ProfileTabBtn?.onClick.RemoveListener(OnProfileTabClicked);
        view.AccountTabBtn?.onClick.RemoveListener(OnAccountTabClicked);
        view.FriendTabBtn?.onClick.RemoveListener(OnFriendTabClicked);
        view.BackBtn?.onClick.RemoveListener(OnBackClicked);
    }

    private void HideAllTabs()
    {
        if (profileViewObj != null) profileViewObj.SetActive(false);
        if (accountViewObj != null) accountViewObj.SetActive(false);
        if (friendViewObj != null) friendViewObj.SetActive(false);
    }

    private void OnProfileTabClicked()
    {
        HideAllTabs();
        if (profileViewObj != null) profileViewObj.SetActive(true);
    }

    private void OnAccountTabClicked()
    {
        HideAllTabs();
        if (accountViewObj != null) accountViewObj.SetActive(true);
    }

    private void OnFriendTabClicked()
    {
        HideAllTabs();
        if (friendViewObj != null) friendViewObj.SetActive(true);
    }

    private void OnBackClicked()
    {
        gameObject.SetActive(false);
    }
}
