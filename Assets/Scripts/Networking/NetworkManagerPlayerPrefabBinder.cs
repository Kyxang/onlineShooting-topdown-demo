using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 场景内不再放玩家时，必须在 Network Manager 上指定 Player Prefab。
/// 若 Inspector 里「Player Prefab」为空，可在本组件上指定同一预制体，会在 Awake 写入 <see cref="NetworkConfig.PlayerPrefab"/>。
/// 预制体根物体必须带 <see cref="NetworkObject"/>。
/// </summary>
[RequireComponent(typeof(NetworkManager))]
[DefaultExecutionOrder(-250)]
public class NetworkManagerPlayerPrefabBinder : MonoBehaviour
{
    [SerializeField]
    [Tooltip("带 NetworkObject 的玩家预制体。Network Manager → Player Prefab 已填时可留空。")]
    private GameObject playerPrefab;

    private void Awake()
    {
        var nm = GetComponent<NetworkManager>();
        if (nm == null)
            return;

        if (playerPrefab == null)
        {
            if (nm.NetworkConfig.PlayerPrefab == null)
            {
                Debug.LogError(
                    "[NetworkManagerPlayerPrefabBinder] 未生成玩家：请在 Network Manager 的 Player Prefab 槽指定玩家预制体，或在「Network Manager Player Prefab Binder」上指定 Player Prefab。");
            }

            return;
        }

        if (playerPrefab.GetComponent<NetworkObject>() == null)
        {
            Debug.LogError($"[NetworkManagerPlayerPrefabBinder] 预制体「{playerPrefab.name}」缺少 NetworkObject 组件。");
            return;
        }

        if (nm.NetworkConfig.PlayerPrefab == null)
            nm.NetworkConfig.PlayerPrefab = playerPrefab;
    }
}
