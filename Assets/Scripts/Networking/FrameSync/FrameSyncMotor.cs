using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Deterministic movement driven only by the frame-sync coordinator (lockstep).
/// Disable Rigidbody-driven <see cref="PlayerMovement"/> while this mode is active.
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class FrameSyncMotor : NetworkBehaviour
{
    [SerializeField] private float moveSpeed = 6f;

    public float MoveSpeed => moveSpeed;

    public override void OnNetworkSpawn()
    {
        FrameSyncWorld.Register(this);
    }

    public override void OnNetworkDespawn()
    {
        FrameSyncWorld.Unregister(this);
    }

    public void ApplySimulatedInput(FramePlayerInput input, float fixedDeltaTime)
    {
        float yaw = FrameSyncMouseAim.YawDegreesFromQuantized(input.YawTenths);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        FrameInputEncoding.Decode(FrameInputEncoding.MovementOnly(input.MoveFireMask), out float h, out float v);
        Vector3 delta = new Vector3(h, 0f, v);
        if (delta.sqrMagnitude > 1f)
            delta.Normalize();

        transform.position += delta * moveSpeed * fixedDeltaTime;
    }
}
