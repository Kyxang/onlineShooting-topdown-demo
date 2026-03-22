using UnityEngine;

public class MovementSpeedBuff : MonoBehaviour
{
    [Header("百分比速度增益")]
    [Tooltip("速度增加百分比（0.1 = 10%）")]
    [Range(0.05f, 0.5f)]
    public float speedPercentage = 0.1f;

    [Tooltip("最大叠加次数（0表示无限）")]
    public int maxStacks = 5;

    private static int currentStacks = 0; // 静态变量记录叠加次数

    void Start()
    {
        ApplyPercentageBuff();
        Destroy(gameObject, 0.1f);
    }

    private void ApplyPercentageBuff()
    {
        PlayerMovement playerMovement = FindObjectOfType<PlayerMovement>();

        if (playerMovement != null)
        {
            // 检查叠加限制
            if (maxStacks > 0 && currentStacks >= maxStacks)
            {
                Debug.Log("已达到最大叠加次数！");
                return;
            }

            currentStacks++;

            float oldSpeed = playerMovement.MoveSpeed;
            float newSpeed = oldSpeed * (1 + speedPercentage);

            playerMovement.MoveSpeed = newSpeed;

            // 显示反馈
            string stackInfo = maxStacks > 0 ? $"(叠加 {currentStacks}/{maxStacks})" : $"(叠加 {currentStacks})";
            Debug.Log($"速度提升{speedPercentage * 100}% {stackInfo}\n{oldSpeed:F1} → {newSpeed:F1}");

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

    // 重置叠加次数（用于新游戏或重置时）
    public static void ResetStacks()
    {
        currentStacks = 0;
    }
}