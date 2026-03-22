using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 帧同步：每逻辑帧收集各客户端「移动+开火掩码 + 鼠标瞄准 yaw」，全员执行相同模拟；PvP 命中在服务器于本帧位移与转向之后结算。
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class FrameSyncCoordinator : NetworkBehaviour
{
    public static FrameSyncCoordinator Instance { get; private set; }

    [SerializeField] [Range(8, 60)] private int simulationRate = 20;
    [SerializeField] [Range(0.02f, 0.3f)] private float inputGraceSeconds = 0.12f;

    private int _serverFrame;
    private readonly Dictionary<ulong, FramePlayerInput> _pendingInputs = new();
    private Coroutine _loop;

    public float FixedStep => 1f / simulationRate;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        if (Instance == null)
            Instance = this;

        if (!NetworkingRuntimeSettings.UseFrameSync)
            return;

        if (IsServer)
            _loop = StartCoroutine(ServerSimulationLoop());
    }

    public override void OnNetworkDespawn()
    {
        if (Instance == this)
            Instance = null;

        if (_loop != null)
        {
            StopCoroutine(_loop);
            _loop = null;
        }
    }

    private IEnumerator ServerSimulationLoop()
    {
        var nm = NetworkManager.Singleton;
        yield return new WaitUntil(() => nm != null && nm.IsServer && nm.ConnectedClientsList.Count > 0);

        while (nm.IsServer)
        {
            _pendingInputs.Clear();
            BeginFrameClientRpc(_serverFrame);

            float waited = 0f;
            while (waited < inputGraceSeconds && !AllClientsSubmitted(nm))
            {
                waited += Time.deltaTime;
                yield return null;
            }

            FramePlayerInput[] batch = BuildOrderedInputs(nm);
            var payload = new FrameBatchPayload { Frame = _serverFrame, Inputs = batch };
            ExecuteFrameClientRpc(payload);

            _serverFrame++;
            yield return new WaitForSeconds(FixedStep);
        }
    }

    private bool AllClientsSubmitted(NetworkManager nm)
    {
        foreach (ulong id in nm.ConnectedClients.Keys)
        {
            if (!_pendingInputs.ContainsKey(id))
                return false;
        }

        return true;
    }

    private FramePlayerInput[] BuildOrderedInputs(NetworkManager nm)
    {
        List<ulong> ids = nm.ConnectedClients.Keys.ToList();
        ids.Sort();

        var inputs = new FramePlayerInput[ids.Count];
        for (int i = 0; i < ids.Count; i++)
        {
            if (!_pendingInputs.TryGetValue(ids[i], out FramePlayerInput inp))
            {
                inp.MoveFireMask = FrameInputEncoding.EncodeFromAxesAndFire(0f, 0f, false);
                inp.YawTenths = 0;
            }

            inputs[i] = inp;
        }

        return inputs;
    }

    [ClientRpc]
    private void BeginFrameClientRpc(int frameIndex)
    {
        if (!NetworkingRuntimeSettings.UseFrameSync)
            return;

        NetworkManager nm = NetworkManager.Singleton;
        GameObject localPlayer = nm != null && nm.LocalClient != null && nm.LocalClient.PlayerObject != null
            ? nm.LocalClient.PlayerObject.gameObject
            : null;

        Vector3 pos = localPlayer != null ? localPlayer.transform.position : Vector3.zero;
        float fallbackYaw = localPlayer != null ? localPlayer.transform.eulerAngles.y : 0f;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        bool fire = Input.GetButton("Fire1");
        byte mask = FrameInputEncoding.EncodeFromAxesAndFire(h, v, fire);
        short yawTenths = FrameSyncMouseAim.QuantizeYawFromMouse(pos, fallbackYaw);

        var input = new FramePlayerInput { MoveFireMask = mask, YawTenths = yawTenths };

        if (!IsServer)
        {
            SubmitInputServerRpc(frameIndex, input.MoveFireMask, input.YawTenths);
        }
        else
        {
            if (nm != null)
                _pendingInputs[nm.LocalClientId] = input;
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void SubmitInputServerRpc(int frameIndex, byte moveFireMask, short yawTenths, ServerRpcParams rpcParams = default)
    {
        if (!NetworkingRuntimeSettings.UseFrameSync)
            return;

        if (frameIndex != _serverFrame)
            return;

        ulong sender = rpcParams.Receive.SenderClientId;
        _pendingInputs[sender] = new FramePlayerInput { MoveFireMask = moveFireMask, YawTenths = yawTenths };
    }

    [ClientRpc]
    private void ExecuteFrameClientRpc(FrameBatchPayload payload)
    {
        if (!NetworkingRuntimeSettings.UseFrameSync)
            return;

        FrameSyncWorld.ApplyFrame(payload.Inputs, FixedStep);

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            FrameSyncPvPCombat.ResolveServerHits(payload.Inputs);
    }
}
