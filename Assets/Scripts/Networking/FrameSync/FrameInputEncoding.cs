using UnityEngine;

/// <summary>
/// 低 4 位：移动轴；bit4(0x10)：本逻辑帧是否开火（帧同步 PvP）。
/// </summary>
public static class FrameInputEncoding
{
    public const byte FireBit = 0x10;
    private const byte MovementMask = 0x0F;

    private const int Neutral = 1;
    private const int Negative = 0;
    private const int Positive = 2;

    public static byte EncodeFromAxes(float horizontal, float vertical)
    {
        int h = horizontal > 0.5f ? Positive : horizontal < -0.5f ? Negative : Neutral;
        int v = vertical > 0.5f ? Positive : vertical < -0.5f ? Negative : Neutral;
        return (byte)(h | (v << 2));
    }

    public static byte EncodeFromAxesAndFire(float horizontal, float vertical, bool fire)
    {
        byte b = EncodeFromAxes(horizontal, vertical);
        if (fire)
            b |= FireBit;
        return b;
    }

    public static bool GetFire(byte mask) => (mask & FireBit) != 0;

    public static byte MovementOnly(byte mask) => (byte)(mask & MovementMask);

    public static void Decode(byte mask, out float horizontal, out float vertical)
    {
        mask = MovementOnly(mask);
        int h = mask & 3;
        int v = (mask >> 2) & 3;
        horizontal = h == Positive ? 1f : h == Negative ? -1f : 0f;
        vertical = v == Positive ? 1f : v == Negative ? -1f : 0f;
    }
}
