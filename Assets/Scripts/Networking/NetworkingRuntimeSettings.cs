/// <summary>
/// 联机会话选项（在联机 UI 点主机/加入前由 Toggle 写入）。
/// <list type="bullet">
/// <item><b>状态同步（UseFrameSync = false）</b>：位移由 <c>NetworkOwnerStateSync</c> + ServerRpc 上报；射击由 <c>Shooting</c> 客户端射线 + <c>NetworkPlayerCombat.ReportHitServerRpc</c>；血量 <c>NetworkVariable</c>。</item>
/// <item><b>帧同步（UseFrameSync = true）</b>：每帧广播「移动+开火掩码 + 鼠标瞄准 yaw（0.1° 量化，与 <c>PlayerMovement</c> 相同 floor 射线）」；<c>FrameSyncMotor</c> 同帧转向并位移；服务器再 <c>FrameSyncPvPCombat.ResolveServerHits</c> 按朝向开火。<c>Shooting</c> 对拥有者关闭，避免重复结算。</item>
/// </list>
/// </summary>
public static class NetworkingRuntimeSettings
{
    public static bool UseFrameSync { get; set; }
}
