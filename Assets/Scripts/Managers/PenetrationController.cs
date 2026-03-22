using UnityEngine;
using System.Collections.Generic;

public class PenetrationController : MonoBehaviour
{
    [Header("穿透设置")]
    public float basePenetrationChance = 0f; // 基础穿透几率
    public int basePenetrationCount = 0;     // 基础穿透数量

    [Header("当前穿透能力")]
    [SerializeField] private float currentPenetrationChance = 0f;
    [SerializeField] private int currentPenetrationCount = 0;

    private Shooting shooting;

    void Start()
    {
        shooting = GetComponent<Shooting>();
        if (shooting == null)
        {
            Debug.LogError("PenetrationController需要Shooting组件！");
            return;
        }

        // 初始化当前值
        currentPenetrationChance = basePenetrationChance;
        currentPenetrationCount = basePenetrationCount;
    }

    public void AddPenetrationChance(float chance)
    {
        currentPenetrationChance += chance;
        currentPenetrationChance = Mathf.Clamp01(currentPenetrationChance);
    }

    public void AddExtraPenetrations(int count)
    {
        currentPenetrationCount += count;
    }

    // 检查是否可以穿透
    public bool ShouldPenetrate()
    {
        return Random.Range(0f, 1f) < currentPenetrationChance;
    }

    // 获取最大穿透敌人数量
    public int GetMaxPenetrations()
    {
        return currentPenetrationCount;
    }

    /// <summary>按距离排序的命中（PvP：带 PlayerHealth / NetworkPlayerCombat 的碰撞体）。</summary>
    public List<RaycastHit> GetPenetratedHits(Ray ray, float maxDistance)
    {
        List<RaycastHit> hits = new List<RaycastHit>();

        RaycastHit[] allHits = Physics.RaycastAll(ray, maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(allHits, (a, b) => a.distance.CompareTo(b.distance));

        List<RaycastHit> playerHits = new List<RaycastHit>();
        foreach (RaycastHit h in allHits)
        {
            if (h.collider.GetComponentInParent<PlayerHealth>() != null)
                playerHits.Add(h);
        }

        if (!ShouldPenetrate() || currentPenetrationCount <= 0)
        {
            if (playerHits.Count > 0)
                hits.Add(playerHits[0]);
            return hits;
        }

        int maxHits = currentPenetrationCount + 1;
        for (int i = 0; i < Mathf.Min(maxHits, playerHits.Count); i++)
            hits.Add(playerHits[i]);

        return hits;
    }
}