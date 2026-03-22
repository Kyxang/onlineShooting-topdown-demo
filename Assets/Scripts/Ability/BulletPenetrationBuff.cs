using UnityEngine;

public class StackableBulletPenetration : MonoBehaviour
{
    [Header("穿透子弹")]
    [Tooltip("穿透几率增加（0.2 = 20%）")]
    [Range(0.1f, 0.5f)]
    public float penetrationChance = 0.2f;

    [Tooltip("额外穿透敌人数量")]
    public int extraPenetrationCount = 1;

    [Tooltip("最大叠加次数")]
    public int maxStacks = 3;

    private static int currentStacks = 0;
    private static float totalPenetrationChance = 0f;
    private static int totalExtraPenetrations = 0;

    void Start()
    {
        ApplyBuff();
        Destroy(gameObject, 0.1f);
    }

    private void ApplyBuff()
    {
        // 获取或添加穿透控制器到射击组件
        Shooting shooting = FindObjectOfType<Shooting>();

        if (shooting != null)
        {
            PenetrationController controller = shooting.GetComponent<PenetrationController>();
            if (controller == null)
            {
                controller = shooting.gameObject.AddComponent<PenetrationController>();
            }

            // 检查叠加限制
            if (maxStacks > 0 && currentStacks >= maxStacks)
            {
                Debug.Log("已达到最大穿透子弹叠加次数！");
                return;
            }

            currentStacks++;
            totalPenetrationChance += penetrationChance;
            totalExtraPenetrations += extraPenetrationCount;

            // 更新穿透效果
            controller.AddPenetrationChance(penetrationChance);
            controller.AddExtraPenetrations(extraPenetrationCount);

            // 显示反馈
            string stackInfo = maxStacks > 0 ? $"(叠加 {currentStacks}/{maxStacks})" : $"(叠加 {currentStacks})";
            Debug.Log($"穿透子弹效果增强！{stackInfo}\n" +
                      $"穿透几率: +{penetrationChance * 100}% (总计: {totalPenetrationChance * 100:F1}%)\n" +
                      $"额外穿透数: +{extraPenetrationCount} (总计: {totalExtraPenetrations})");

            // 播放效果
            PlayEffects();
        }
    }

    private void PlayEffects()
    {
        // 特效
        ParticleSystem ps = GetComponent<ParticleSystem>();
        if (ps != null) ps.Play();

        // 音效
        AudioSource audio = GetComponent<AudioSource>();
        if (audio != null) audio.Play();
    }

    // 重置叠加次数
    public static void ResetStacks()
    {
        currentStacks = 0;
        totalPenetrationChance = 0f;
        totalExtraPenetrations = 0;
    }
}