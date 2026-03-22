using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 帧同步 PvP：在每一逻辑帧、全员完成位移与<strong>鼠标量化 yaw 转向</strong>后，由<strong>服务器</strong>解析「是否开火」并做射线检测，
/// 再调用 <see cref="NetworkPlayerCombat.ServerApplyDamage"/>。
/// </summary>
public static class FrameSyncPvPCombat
{
    public static float HitDamage = 12f;
    public static float HitRange = 80f;
    public static float RayHeight = 0.6f;

    public static void ResolveServerHits(FramePlayerInput[] inputsBySortedClientIndex)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            return;

        IReadOnlyList<FrameSyncMotor> motors = FrameSyncWorld.GetMotorsSnapshot();
        int count = Mathf.Min(motors.Count, inputsBySortedClientIndex.Length);

        for (int i = 0; i < count; i++)
        {
            if (!FrameInputEncoding.GetFire(inputsBySortedClientIndex[i].MoveFireMask))
                continue;

            FrameSyncMotor motor = motors[i];
            if (motor == null || motor.NetworkObject == null)
                continue;

            Vector3 origin = motor.transform.position + Vector3.up * RayHeight;
            Vector3 dir = motor.transform.forward;

            if (!Physics.Raycast(origin, dir, out RaycastHit hit, HitRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                continue;

            NetworkObject victimNo = hit.collider.GetComponentInParent<NetworkObject>();
            if (victimNo == null)
                continue;

            if (victimNo.NetworkObjectId == motor.NetworkObject.NetworkObjectId)
                continue;

            NetworkPlayerCombat victimCombat = victimNo.GetComponent<NetworkPlayerCombat>();
            victimCombat?.ServerApplyDamage(HitDamage);
        }
    }
}
