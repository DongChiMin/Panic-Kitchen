using UnityEngine;
using UnityEngine.UI;

public class ProfilePanelView : MonoBehaviour
{
    [SerializeField] private Button profileTabBtn;
    [SerializeField] private Button accountTabBtn;
    [SerializeField] private Button friendTabBtn;
    [SerializeField] private Button backBtn;

    public Button ProfileTabBtn => profileTabBtn;
    public Button AccountTabBtn => accountTabBtn;
    public Button FriendTabBtn => friendTabBtn;
    public Button BackBtn => backBtn;
}
