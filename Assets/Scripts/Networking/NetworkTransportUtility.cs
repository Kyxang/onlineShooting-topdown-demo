using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

/// <summary>
/// 若未在 Inspector 指定 Transport，则自动在同一物体上添加并绑定 <see cref="UnityTransport"/>，避免 StartHost 报 “No transport has been selected!”。
/// </summary>
public static class NetworkTransportUtility
{
    public static void EnsureUnityTransportAssigned(NetworkManager networkManager)
    {
        if (networkManager == null || networkManager.NetworkConfig == null)
            return;

        if (networkManager.NetworkConfig.NetworkTransport != null)
            return;

        UnityTransport utp = networkManager.GetComponent<UnityTransport>();
        if (utp == null)
            utp = networkManager.gameObject.AddComponent<UnityTransport>();

        networkManager.NetworkConfig.NetworkTransport = utp;
    }
}

/// <summary>
/// 可选：挂在带 <see cref="NetworkManager"/> 的物体上，在 Awake 时执行一次自动绑定（不经过联机 UI 也能生效）。
/// </summary>
[RequireComponent(typeof(NetworkManager))]
[DefaultExecutionOrder(-200)]
public class NetworkManagerTransportEnsure : MonoBehaviour
{
    private void Awake()
    {
        NetworkTransportUtility.EnsureUnityTransportAssigned(GetComponent<NetworkManager>());
    }
}
