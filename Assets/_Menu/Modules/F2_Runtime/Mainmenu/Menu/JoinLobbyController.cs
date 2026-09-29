using System.Collections;
using PanicKitchen.Data;
using PanicKitchen.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

/// <summary>
/// Xử lý UI Join Lobby ở Main Menu Scene.
/// Dùng NetworkManager.Singleton trực tiếp vì LobbyNetworkManager
/// chỉ tồn tại trong Lobby Scene.
/// </summary>
public class JoinLobbyController : MonoBehaviour
{
    [SerializeField] private JoinLobbyView view;

    [Tooltip("Thời gian tối đa chờ kết nối (giây) trước khi báo lỗi timeout")]
    [SerializeField] private float connectionTimeoutSeconds = 5f;

    private bool _isConnecting = false;
    private Coroutine _timeoutCoroutine;

    private void OnEnable()
    {
        view.JoinButon.onClick.AddListener(OnJoinClicked);
        view.BackButon.onClick.AddListener(OnBackClicked);

        if (view.AnnouField != null) view.AnnouField.text = "";
        if (view.IDInput    != null) view.IDInput.text    = "";
        if (view.JoinButon  != null) view.JoinButon.interactable = true;
        _isConnecting = false;
    }

    private void OnDisable()
    {
        view.JoinButon.onClick.RemoveListener(OnJoinClicked);
        view.BackButon.onClick.RemoveListener(OnBackClicked);

        UnbindCallbacks();
        CancelTimeout();
        _isConnecting = false;
    }

    private void OnBackClicked()
    {
        if (_isConnecting) CancelConnection();
        view.gameObject.SetActive(false);
    }

    private void OnJoinClicked()
    {
        if (_isConnecting) return;

        string code = view.IDInput.text.Trim();

        if (string.IsNullOrEmpty(code))
        {
            view.AnnouField.text = "Vui lòng nhập mã lobby!";
            return;
        }

        if (code.Length < 4)
        {
            view.AnnouField.text = "Mã lobby phải có ít nhất 4 ký tự!";
            return;
        }

        if (!IsValidLobbyCode(code))
        {
            view.AnnouField.text = "Mã lobby không hợp lệ!";
            return;
        }

        string ipToConnect = RoomData.DecodeLobbyCodeToIP(code);
        if (!System.Net.IPAddress.TryParse(ipToConnect, out _))
        {
            view.AnnouField.text = "Mã phòng không hợp lệ (không decode được IP)!";
            return;
        }

        BeginConnection(code, ipToConnect);
    }

    private void BeginConnection(string code, string ip)
    {
        if (NetworkManager.Singleton == null)
        {
            view.AnnouField.text = "Lỗi hệ thống: NetworkManager chưa khởi tạo!";
            return;
        }

        if (NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();

        _isConnecting = true;
        view.AnnouField.text        = $"Đang kết nối tới {ip}...";
        view.JoinButon.interactable = false;

        if (RoomData.Instance != null)
            RoomData.Instance.SetupAsClient(code);

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (transport != null)
            transport.SetConnectionData(ip, 7777);

        BindCallbacks();
        NetworkManager.Singleton.StartClient();
        _timeoutCoroutine = StartCoroutine(ConnectionTimeout());
    }

    private void BindCallbacks()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnClientConnectedCallback  += OnConnectedSuccessfully;
        NetworkManager.Singleton.OnTransportFailure         += OnConnectionFailed;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnConnectionRejected;
    }

    private void UnbindCallbacks()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnClientConnectedCallback  -= OnConnectedSuccessfully;
        NetworkManager.Singleton.OnTransportFailure         -= OnConnectionFailed;
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnConnectionRejected;
    }

    // OnClientConnectedCallback fires for every client — filter to local only
    private void OnConnectedSuccessfully(ulong clientId)
    {
        if (NetworkManager.Singleton == null) return;
        if (clientId != NetworkManager.Singleton.LocalClientId) return;

        UnbindCallbacks();
        CancelTimeout();

        _isConnecting = false;
        GameFlowManager.Instance.GoToLobby();
    }

    private void OnConnectionFailed()
    {
        UnbindCallbacks();
        CancelTimeout();

        _isConnecting = false;
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();

        if (RoomData.Instance != null) RoomData.Instance.Clear();

        view.AnnouField.text        = "Không tìm thấy phòng! Kiểm tra lại mã phòng và mạng.";
        view.JoinButon.interactable = true;
    }

    // OnClientDisconnectCallback với clientId == ServerClientId = server từ chối kết nối
    private void OnConnectionRejected(ulong clientId)
    {
        if (NetworkManager.Singleton != null && clientId != NetworkManager.ServerClientId) return;

        UnbindCallbacks();
        CancelTimeout();

        _isConnecting = false;
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();

        if (RoomData.Instance != null) RoomData.Instance.Clear();

        view.AnnouField.text        = "Phòng không tồn tại hoặc đã đầy!";
        view.JoinButon.interactable = true;
    }

    private IEnumerator ConnectionTimeout()
    {
        yield return new WaitForSeconds(connectionTimeoutSeconds);

        if (!_isConnecting) yield break;

        UnbindCallbacks();
        _isConnecting = false;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();

        if (RoomData.Instance != null) RoomData.Instance.Clear();

        view.AnnouField.text        = $"Hết thời gian chờ ({connectionTimeoutSeconds}s). Không tìm thấy phòng!";
        view.JoinButon.interactable = true;
    }

    private void CancelConnection()
    {
        UnbindCallbacks();
        CancelTimeout();

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();

        if (RoomData.Instance != null) RoomData.Instance.Clear();

        _isConnecting               = false;
        view.JoinButon.interactable = true;
    }

    private void CancelTimeout()
    {
        if (_timeoutCoroutine != null)
        {
            StopCoroutine(_timeoutCoroutine);
            _timeoutCoroutine = null;
        }
    }

    private bool IsValidLobbyCode(string code)
    {
        foreach (char c in code)
        {
            if (!char.IsLetterOrDigit(c) && c != '-' && c != '.')
                return false;
        }
        return true;
    }
}
