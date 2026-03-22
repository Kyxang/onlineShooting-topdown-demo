using UnityEngine;

/// <summary>
/// 帧同步用：与 <see cref="PlayerMovement"/> 相同思路（相机射线打 floor 层），将瞄准方向量化为 yaw。
/// </summary>
public static class FrameSyncMouseAim
{
    private const int MaxYawTenths = 1800;

    /// <summary>从鼠标在地面上的落点计算角色绕 Y 的欧拉角（度），再量化为 short（0.1°）。</summary>
    public static short QuantizeYawFromMouse(Vector3 characterWorldPosition, float fallbackYawDegrees)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return QuantizeYawDegrees(fallbackYawDegrees);

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        int floorMask = LayerMask.GetMask("floor");
        if (floorMask == 0)
            return QuantizeYawDegrees(fallbackYawDegrees);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, floorMask))
        {
            Vector3 dir = hit.point - characterWorldPosition;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f)
                return QuantizeYawDegrees(fallbackYawDegrees);

            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            return QuantizeYawDegrees(yaw);
        }

        return QuantizeYawDegrees(fallbackYawDegrees);
    }

    public static short QuantizeYawDegrees(float eulerYDegrees)
    {
        float y = eulerYDegrees;
        while (y > 180f)
            y -= 360f;
        while (y < -180f)
            y += 360f;

        int tenths = Mathf.RoundToInt(y * 10f);
        tenths = Mathf.Clamp(tenths, -MaxYawTenths, MaxYawTenths);
        return (short)tenths;
    }

    public static float YawDegreesFromQuantized(short yawTenths)
    {
        return yawTenths / 10f;
    }
}
