using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimal lobby UI: choose frame-sync vs state-sync, set IP/port, Host or Client.
/// Requires a scene <see cref="NetworkManager"/> with <see cref="UnityTransport"/>.
/// 将本脚本挂在<strong>不会被隐藏</strong>的物体上（例如 Canvas 根或联机面板的父物体），把「联机面板根」指到要显示/隐藏的 <c>lobbyPanelRoot</c>。
/// </summary>
public class NetworkSessionUI : MonoBehaviour
{
    [Header("联机面板")]
    [Tooltip("联机成功后 SetActive(false)，断开或 Shutdown 后重新显示。勿与本脚本同物体（隐藏后脚本会停用）。")]
    [SerializeField] private GameObject lobbyPanelRoot;

    [SerializeField] private InputField addressInput;
    [SerializeField] private InputField portInput;
    [SerializeField] private Toggle frameSyncToggle;
    [SerializeField] private Button hostButton;
    [SerializeField] private Button clientButton;
    [SerializeField] private Button shutdownButton;

    private NetworkManager _networkManager;

    private void OnEnable()
    {
        if (hostButton != null)
            hostButton.onClick.AddListener(StartHostClicked);
        if (clientButton != null)
            clientButton.onClick.AddListener(StartClientClicked);
        if (shutdownButton != null)
            shutdownButton.onClick.AddListener(ShutdownClicked);
    }

    private void OnDisable()
    {
        if (hostButton != null)
            hostButton.onClick.RemoveListener(StartHostClicked);
        if (clientButton != null)
            clientButton.onClick.RemoveListener(StartClientClicked);
        if (shutdownButton != null)
            shutdownButton.onClick.RemoveListener(ShutdownClicked);
    }

    private void Start()
    {
        if (lobbyPanelRoot == gameObject)
            Debug.LogWarning($"{nameof(NetworkSessionUI)}：{nameof(lobbyPanelRoot)} 不应与本脚本在同一物体上，否则隐藏后按钮与网络回调会失效。请把脚本挂到父物体并指定子面板。");

        _networkManager = NetworkManager.Singleton;
        if (lobbyPanelRoot != null && _networkManager != null)
        {
            _networkManager.OnClientConnectedCallback += OnClientConnectedForLobbyPanel;
            _networkManager.OnClientDisconnectCallback += OnClientDisconnectedForLobbyPanel;
            _networkManager.OnServerStopped += OnServerStoppedForLobbyPanel;
            RefreshLobbyPanelVisibility();
        }
        else if (lobbyPanelRoot != null)
        {
            lobbyPanelRoot.SetActive(true);
        }
    }

    private void OnDestroy()
    {
        if (_networkManager == null)
            return;

        _networkManager.OnClientConnectedCallback -= OnClientConnectedForLobbyPanel;
        _networkManager.OnClientDisconnectCallback -= OnClientDisconnectedForLobbyPanel;
        _networkManager.OnServerStopped -= OnServerStoppedForLobbyPanel;
    }

    private void OnClientConnectedForLobbyPanel(ulong clientId)
    {
        if (lobbyPanelRoot == null || _networkManager == null)
            return;

        if (clientId != _networkManager.LocalClientId)
            return;

        lobbyPanelRoot.SetActive(false);
    }

    private void OnClientDisconnectedForLobbyPanel(ulong clientId)
    {
        if (lobbyPanelRoot == null || _networkManager == null)
            return;

        if (clientId != _networkManager.LocalClientId)
            return;

        lobbyPanelRoot.SetActive(true);
    }

    private void OnServerStoppedForLobbyPanel(bool _)
    {
        if (lobbyPanelRoot != null)
            lobbyPanelRoot.SetActive(true);
    }

    private void RefreshLobbyPanelVisibility()
    {
        if (lobbyPanelRoot == null || _networkManager == null)
            return;

        bool inSession = _networkManager.IsListening && _networkManager.IsClient;
        lobbyPanelRoot.SetActive(!inSession);
    }

    private void ApplyTransport()
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("NetworkManager.Singleton is null. Add a NetworkManager to the scene.");
            return;
        }

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (transport == null)
        {
            Debug.LogError("UnityTransport is missing on NetworkManager.");
            return;
        }

        string address = addressInput == null || string.IsNullOrWhiteSpace(addressInput.text)
            ? "127.0.0.1"
            : addressInput.text.Trim();

        ushort port = 7777;
        if (portInput != null && ushort.TryParse(portInput.text.Trim(), out ushort parsed))
            port = parsed;

        transport.SetConnectionData(address, port);
    }

    private void StartHostClicked()
    {
        if (NetworkManager.Singleton == null)
            return;

        NetworkingRuntimeSettings.UseFrameSync = frameSyncToggle != null && frameSyncToggle.isOn;
        NetworkTransportUtility.EnsureUnityTransportAssigned(NetworkManager.Singleton);
        ApplyTransport();
        NetworkManager.Singleton.StartHost();
    }

    private void StartClientClicked()
    {
        if (NetworkManager.Singleton == null)
            return;

        NetworkingRuntimeSettings.UseFrameSync = frameSyncToggle != null && frameSyncToggle.isOn;
        NetworkTransportUtility.EnsureUnityTransportAssigned(NetworkManager.Singleton);
        ApplyTransport();
        NetworkManager.Singleton.StartClient();
    }

    private void ShutdownClicked()
    {
        if (NetworkManager.Singleton == null)
            return;

        NetworkingRuntimeSettings.UseFrameSync = false;
        NetworkManager.Singleton.Shutdown();
    }
}
