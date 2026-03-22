using Unity.Netcode;

/// <summary>
/// 单名玩家一帧的锁定步进输入：移动/开火掩码 + 鼠标瞄准 yaw（0.1° 量化）。
/// </summary>
public struct FramePlayerInput
{
    public byte MoveFireMask;
    public short YawTenths;
}

/// <summary>
/// 一帧内所有客户端的输入序列（与 sorted client id 顺序一致）。
/// </summary>
public struct FrameBatchPayload : INetworkSerializable
{
    public int Frame;
    public FramePlayerInput[] Inputs;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Frame);

        int length = 0;
        if (serializer.IsReader)
        {
            serializer.SerializeValue(ref length);
            Inputs = new FramePlayerInput[length];
            for (int i = 0; i < length; i++)
            {
                serializer.SerializeValue(ref Inputs[i].MoveFireMask);
                serializer.SerializeValue(ref Inputs[i].YawTenths);
            }
        }
        else
        {
            length = Inputs == null ? 0 : Inputs.Length;
            serializer.SerializeValue(ref length);
            for (int i = 0; i < length; i++)
            {
                serializer.SerializeValue(ref Inputs[i].MoveFireMask);
                serializer.SerializeValue(ref Inputs[i].YawTenths);
            }
        }
    }
}
