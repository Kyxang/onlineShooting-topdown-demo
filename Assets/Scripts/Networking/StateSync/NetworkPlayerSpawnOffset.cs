using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 按 OwnerClientId 在服务器上错开出生位置，避免多名玩家叠在同一坐标；并立刻刷新 NetworkOwnerStateSync 的同步变量。
/// 挂在玩家根物体（与 NetworkObject 同物体）上。
/// </summary>
[RequireComponent(typeof(NetworkObject))]
[DefaultExecutionOrder(-50)]
public class NetworkPlayerSpawnOffset : NetworkBehaviour
{
    [SerializeField] private float horizontalSpacing = 2.5f;

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        transform.position += new Vector3(OwnerClientId * horizontalSpacing, 0f, 0f);

        var sync = GetComponent<NetworkOwnerStateSync>();
        if (sync != null)
            sync.ServerWriteTransformToNetVariables();
    }
}
