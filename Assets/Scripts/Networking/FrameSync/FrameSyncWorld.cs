using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Registry of simulated players for frame synchronization. Order matches sorted client ids on the server.
/// </summary>
public static class FrameSyncWorld
{
    private static readonly List<FrameSyncMotor> Motors = new();

    public static void Register(FrameSyncMotor motor)
    {
        if (motor == null || Motors.Contains(motor))
            return;

        Motors.Add(motor);
        SortMotors();
    }

    public static void Unregister(FrameSyncMotor motor)
    {
        Motors.Remove(motor);
    }

    public static void Clear()
    {
        Motors.Clear();
    }

    private static void SortMotors()
    {
        Motors.Sort((a, b) =>
        {
            ulong idA = a.NetworkObject != null ? a.NetworkObject.OwnerClientId : 0;
            ulong idB = b.NetworkObject != null ? b.NetworkObject.OwnerClientId : 0;
            return idA.CompareTo(idB);
        });
    }

    public static void ApplyFrame(FramePlayerInput[] inputsBySortedClientIndex, float fixedDeltaTime)
    {
        int count = Mathf.Min(Motors.Count, inputsBySortedClientIndex.Length);
        for (int i = 0; i < count; i++)
            Motors[i].ApplySimulatedInput(inputsBySortedClientIndex[i], fixedDeltaTime);
    }

    /// <summary>供帧同步 PvP 在服务器上按与掩码相同的客户端顺序做命中检测。</summary>
    public static List<FrameSyncMotor> GetMotorsSnapshot()
    {
        return new List<FrameSyncMotor>(Motors);
    }
}
