using Unity.Netcode;
using UnityEngine;

/// <summary>
/// State synchronization: owner moves locally; server owns replicated NetworkVariables.
/// Remote peers interpolate toward authoritative position/rotation.
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkOwnerStateSync : NetworkBehaviour
{
    [SerializeField] private float interpolateSpeed = 15f;
    [SerializeField] private int serverRpcEveryNthFrame = 2;

    private readonly NetworkVariable<Vector3> _netPosition = new(
        Vector3.zero,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private readonly NetworkVariable<Quaternion> _netRotation = new(
        Quaternion.identity,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    public override void OnNetworkSpawn()
    {
        if (NetworkingRuntimeSettings.UseFrameSync)
            return;

        if (IsServer)
        {
            _netPosition.Value = transform.position;
            _netRotation.Value = transform.rotation;
        }
        else if (!IsOwner)
        {
            transform.SetPositionAndRotation(_netPosition.Value, _netRotation.Value);
        }
    }

    private void Update()
    {
        if (!IsSpawned || NetworkingRuntimeSettings.UseFrameSync)
            return;

        if (IsOwner)
        {
            if (IsServer)
            {
                _netPosition.Value = transform.position;
                _netRotation.Value = transform.rotation;
            }
            else if (serverRpcEveryNthFrame <= 1 || Time.frameCount % serverRpcEveryNthFrame == 0)
            {
                SubmitTransformServerRpc(transform.position, transform.rotation);
            }
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, _netPosition.Value, Time.deltaTime * interpolateSpeed);
            transform.rotation = Quaternion.Slerp(transform.rotation, _netRotation.Value, Time.deltaTime * interpolateSpeed);
        }
    }

    [ServerRpc]
    private void SubmitTransformServerRpc(Vector3 position, Quaternion rotation)
    {
        _netPosition.Value = position;
        _netRotation.Value = rotation;
    }

    /// <summary>服务器在修改出生位置等之后，把当前 Transform 写入同步变量（避免与出生偏移执行顺序导致首帧错位）。</summary>
    public void ServerWriteTransformToNetVariables()
    {
        if (!IsSpawned || NetworkingRuntimeSettings.UseFrameSync || !IsServer)
            return;

        _netPosition.Value = transform.position;
        _netRotation.Value = transform.rotation;
    }
}
