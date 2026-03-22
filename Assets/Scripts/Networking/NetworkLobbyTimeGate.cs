using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 在「本地尚未成功联入会话」时保持 Time.timeScale = 0。
/// 主机上 OnClientConnected 有时不会触发，因此用 LateUpdate 轮询 IsListening + IsClient/IsHost 作为可靠解锁。
/// timeScale=0 会导致 FixedUpdate 与 InvokeRepeating 不推进，表现为无法移动、敌人生成停止。
/// </summary>
[DefaultExecutionOrder(-40)]
public class NetworkLobbyTimeGate : MonoBehaviour
{
    [Tooltip("关闭则完全不干预 timeScale（例如纯单机同场景调试）。")]
    [SerializeField] private bool pauseUntilConnected = true;

    [Tooltip("不拖则使用运行时的 NetworkManager.Singleton。")]
    [SerializeField] private NetworkManager networkManager;

    private NetworkManager _nm;
    private bool _networkGameplayUnlocked;
    private bool _callbacksHooked;

    private void Awake()
    {
        RefreshManagerReference();
    }

    private void OnEnable()
    {
        RefreshManagerReference();
        TryHookCallbacks();
        if (pauseUntilConnected && _nm != null)
            SyncUnlockedFromSession();
    }

    private void OnDisable()
    {
        UnhookCallbacks();
    }

    private void Start()
    {
        RefreshManagerReference();
        TryHookCallbacks();

        if (!pauseUntilConnected || _nm == null)
            return;

        SyncUnlockedFromSession();
        if (!_networkGameplayUnlocked)
            Time.timeScale = 0f;
    }

    private void LateUpdate()
    {
        if (!pauseUntilConnected)
            return;

        RefreshManagerReference();
        TryHookCallbacks();

        if (_nm == null)
            return;

        bool ready = IsLocalSessionReady(_nm);

        if (ready)
        {
            if (!_networkGameplayUnlocked)
            {
                _networkGameplayUnlocked = true;
                Time.timeScale = 1f;
            }
        }
        else
        {
            if (_networkGameplayUnlocked)
            {
                _networkGameplayUnlocked = false;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = 0f;
            }
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        if (_nm == null || clientId != _nm.LocalClientId)
            return;

        _networkGameplayUnlocked = true;
        Time.timeScale = 1f;
    }

    private void OnClientDisconnected(ulong clientId)
    {
        if (_nm == null || clientId != _nm.LocalClientId)
            return;

        _networkGameplayUnlocked = false;
        Time.timeScale = 0f;
    }

    private void OnServerStopped(bool _)
    {
        _networkGameplayUnlocked = false;
        Time.timeScale = 0f;
    }

    private void RefreshManagerReference()
    {
        if (_nm == null)
            _nm = networkManager != null ? networkManager : NetworkManager.Singleton;
    }

    private void TryHookCallbacks()
    {
        if (_nm == null || _callbacksHooked || !pauseUntilConnected)
            return;

        _nm.OnClientConnectedCallback += OnClientConnected;
        _nm.OnClientDisconnectCallback += OnClientDisconnected;
        _nm.OnServerStopped += OnServerStopped;
        _callbacksHooked = true;
    }

    private void UnhookCallbacks()
    {
        if (_nm == null || !_callbacksHooked)
            return;

        _nm.OnClientConnectedCallback -= OnClientConnected;
        _nm.OnClientDisconnectCallback -= OnClientDisconnected;
        _nm.OnServerStopped -= OnServerStopped;
        _callbacksHooked = false;
    }

    private void SyncUnlockedFromSession()
    {
        if (_nm == null)
        {
            _networkGameplayUnlocked = false;
            return;
        }

        _networkGameplayUnlocked = IsLocalSessionReady(_nm);
        if (_networkGameplayUnlocked)
            Time.timeScale = 1f;
    }

    private static bool IsLocalSessionReady(NetworkManager nm)
    {
        if (!nm.IsListening)
            return false;

        return nm.IsClient || nm.IsHost;
    }
}
