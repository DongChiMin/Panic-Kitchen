using PanicKitchen.Data;
using PanicKitchen.UI;
using UnityEngine;

public class PlayController : MonoBehaviour
{
    [SerializeField] private PlayView      view;
    [SerializeField] private JoinLobbyView joinLobbyView;

    private void OnEnable()
    {
        if (view == null) return;

        if (view.JoinLobbyBtn   != null) view.JoinLobbyBtn.onClick.AddListener(OnJoinLobbyClicked);
        if (view.CreateLobbyBtn != null) view.CreateLobbyBtn.onClick.AddListener(OnCreateLobbyClicked);

        if (joinLobbyView != null && joinLobbyView.BackButon != null)
            joinLobbyView.BackButon.onClick.AddListener(OnJoinLobbyBackClicked);
    }

    private void OnDisable()
    {
        if (view == null) return;
        if (view.JoinLobbyBtn   != null) view.JoinLobbyBtn.onClick.RemoveListener(OnJoinLobbyClicked);
        if (view.CreateLobbyBtn != null) view.CreateLobbyBtn.onClick.RemoveListener(OnCreateLobbyClicked);

        if (joinLobbyView != null && joinLobbyView.BackButon != null)
            joinLobbyView.BackButon.onClick.RemoveListener(OnJoinLobbyBackClicked);
    }

    private void Start()
    {
        if (joinLobbyView != null)
            joinLobbyView.gameObject.SetActive(false);
    }

    private void OnJoinLobbyClicked()
    {
        if (joinLobbyView != null)
            joinLobbyView.gameObject.SetActive(true);
    }

    private void OnJoinLobbyBackClicked() { }

    private void OnCreateLobbyClicked()
    {
        if (RoomData.Instance == null || GameFlowManager.Instance == null)
        {
            Debug.LogError("[PlayController] Cannot create lobby: core systems are missing. Start from Bootstrap_Scene.", this);
            return;
        }

        string code = GenerateLobbyCode();
        RoomData.Instance.SetupAsHost(code, maxPlayers: 4);
        GameFlowManager.Instance.GoToLobby();
    }

    // Mã hóa 2 cụm cuối của LAN IP thành 6 chữ số: 192.168.1.15 → "001015"
    private string GenerateLobbyCode()
    {
        string localIP = "127.0.0.1";
        try
        {
            var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    localIP = ip.ToString();
                    break;
                }
            }
        }
        catch { }

        string[] parts = localIP.Split('.');
        if (parts.Length == 4)
        {
            if (int.TryParse(parts[2], out int p3) && int.TryParse(parts[3], out int p4))
                return $"{p3:D3}{p4:D3}";
        }

        return Random.Range(0, 1000000).ToString("D6");
    }
}
