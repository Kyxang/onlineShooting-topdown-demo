using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Spawns with the player prefab: enables local input only for the owning client and wires sync mode.
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class PlayerNetworkState : NetworkBehaviour
{
    public override void OnNetworkSpawn()
    {
        var motor = GetComponent<FrameSyncMotor>();
        if (NetworkingRuntimeSettings.UseFrameSync)
        {
            if (motor != null)
                motor.enabled = true;
            ConfigureFrameSyncPlayer();
        }
        else
        {
            if (motor != null)
                motor.enabled = false;
            ConfigureStateSyncPlayer();
        }
    }

    private void ConfigureStateSyncPlayer()
    {
        var movement = GetComponent<PlayerMovement>();
        var shooting = GetComponentInChildren<Shooting>();

        if (IsOwner)
        {
            if (movement != null)
                movement.enabled = true;
            if (shooting != null)
                shooting.enabled = true;
            return;
        }

        if (movement != null)
            movement.enabled = false;

        if (shooting != null)
            shooting.enabled = false;
    }

    private void ConfigureFrameSyncPlayer()
    {
        var movement = GetComponent<PlayerMovement>();
        if (movement != null)
            movement.enabled = false;

        var shooting = GetComponentInChildren<Shooting>();
        if (shooting != null)
            shooting.enabled = false;

        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}
