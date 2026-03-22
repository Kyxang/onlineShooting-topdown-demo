using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 联机 PvP：血量由服务器通过 <see cref="NetworkVariable{T}"/> 同步（状态同步核心）。
/// 受击来自 <see cref="ReportHitServerRpc"/>（状态同步射击）或帧同步回合内的 <see cref="ServerApplyDamage"/>。
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkPlayerCombat : NetworkBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [Header("死亡后")]
    [SerializeField] private bool restartMatchOnDeath = true;
    [SerializeField] private float matchRestartDelaySeconds = 2f;
    [SerializeField] private float respawnDelaySeconds = 3f;

    private readonly NetworkVariable<float> _networkedHealth = new(
        100f,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private PlayerHealth _playerHealth;
    private Coroutine _serverRespawnRoutine;
    private bool _restartScheduled;

    public float NetworkedHealthValue => _networkedHealth.Value;

    public override void OnNetworkSpawn()
    {
        _playerHealth = GetComponent<PlayerHealth>();
        _playerHealth?.AlignMaxHealth(maxHealth);

        _networkedHealth.OnValueChanged += OnHealthChanged;
        if (IsServer)
            _networkedHealth.Value = maxHealth;

        if (_playerHealth != null)
            _playerHealth.SyncFromNetworkHealth(_networkedHealth.Value, _networkedHealth.Value);
    }

    public override void OnNetworkDespawn()
    {
        _networkedHealth.OnValueChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(float previous, float current)
    {
        if (_playerHealth == null)
            _playerHealth = GetComponent<PlayerHealth>();
        _playerHealth?.SyncFromNetworkHealth(current, previous);
    }

    /// <summary>仅服务器：帧同步每帧结算命中时调用。</summary>
    public void ServerApplyDamage(float damage)
    {
        if (!IsServer || !IsSpawned)
            return;

        if (_networkedHealth.Value <= 0f)
            return;

        _networkedHealth.Value = Mathf.Max(0f, _networkedHealth.Value - damage);

        if (_networkedHealth.Value <= 0f)
        {
            if (restartMatchOnDeath)
            {
                if (!_restartScheduled)
                {
                    _restartScheduled = true;
                    RestartMatchClientRpc(SceneManager.GetActiveScene().buildIndex, matchRestartDelaySeconds);
                }
            }
            else if (_serverRespawnRoutine == null)
            {
                _serverRespawnRoutine = StartCoroutine(ServerRespawnAfterDelay());
            }
        }
    }

    [ClientRpc]
    private void RestartMatchClientRpc(int buildIndex, float delay)
    {
        StartCoroutine(RestartMatchFlow(buildIndex, delay));
    }

    private static IEnumerator RestartMatchFlow(int buildIndex, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();
        SceneManager.LoadScene(buildIndex);
    }

    private IEnumerator ServerRespawnAfterDelay()
    {
        yield return new WaitForSecondsRealtime(respawnDelaySeconds);
        _networkedHealth.Value = maxHealth;
        _serverRespawnRoutine = null;
    }

    /// <summary>状态同步：射击方客户端上报命中，服务器校验后扣血。</summary>
    [ServerRpc]
    private void ReportHitServerRpc(ulong victimNetworkObjectId, float damage, ServerRpcParams rpcParams = default)
    {
        if (!IsServer)
            return;

        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(victimNetworkObjectId, out NetworkObject victimNo))
            return;

        if (victimNo.NetworkObjectId == NetworkObjectId)
            return;

        NetworkPlayerCombat victimCombat = victimNo.GetComponent<NetworkPlayerCombat>();
        victimCombat?.ServerApplyDamage(damage);
    }

    /// <summary>由本地拥有者的 <see cref="Shooting"/> 调用。</summary>
    public void RequestDamageHit(ulong victimNetworkObjectId, float damage)
    {
        if (!IsOwner)
            return;

        ReportHitServerRpc(victimNetworkObjectId, damage);
    }
}
