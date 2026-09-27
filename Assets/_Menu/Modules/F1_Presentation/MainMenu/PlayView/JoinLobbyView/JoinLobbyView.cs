using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class JoinLobbyView : MonoBehaviour
{
    [SerializeField] private TMP_InputField idInputField;
    [SerializeField] private TMP_Text       annouField;
    [SerializeField] private Button         joinBtn;
    [SerializeField] private Button         backBtn;

    public TMP_InputField IDInput   => idInputField;
    public TMP_Text       AnnouField => annouField;
    public Button         JoinButon  => joinBtn;
    public Button         BackButon => backBtn;
}
