using UnityEngine;

public class StackableDoubleShot : MonoBehaviour
{
    [Header("双重射击")]
    [Tooltip("额外子弹数量")]
    [Range(1, 3)]
    public int extraBullets = 1;

    [Tooltip("子弹散射角度")]
    [Range(1f, 30f)]
    public float spreadAngle = 10f;

    [Tooltip("最大叠加次数")]
    public int maxStacks = 3;

    private static int currentStacks = 0;
    private static int totalExtraBullets = 0;
    private static float totalSpreadAngle = 0f;

    void Start()
    {
        ApplyBuff();
        Destroy(gameObject, 0.1f);
    }

    private void ApplyBuff()
    {
        // 获取射击组件
        Shooting shooting = FindObjectOfType<Shooting>();

        if (shooting != null)
        {
            DoubleShotController controller = shooting.GetComponent<DoubleShotController>();
            if (controller == null)
            {
                controller = shooting.gameObject.AddComponent<DoubleShotController>();
            }

            // 检查叠加限制
            if (maxStacks > 0 && currentStacks >= maxStacks)
            {
                Debug.Log("已达到最大双重射击叠加次数！");
                return;
            }

            currentStacks++;
            totalExtraBullets += extraBullets;
            totalSpreadAngle += spreadAngle;

            // 更新双重射击效果
            controller.AddDoubleShot(extraBullets, spreadAngle);

            // 显示反馈
            string stackInfo = maxStacks > 0 ? $"(叠加 {currentStacks}/{maxStacks})" : $"(叠加 {currentStacks})";
            Debug.Log($"获得双重射击效果！{stackInfo}\n" +
                      $"额外子弹: +{extraBullets} (总计: {totalExtraBullets})\n" +
                      $"散射角度: +{spreadAngle}° (总计: {totalSpreadAngle}°)");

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
        totalExtraBullets = 0;
        totalSpreadAngle = 0f;
    }
}