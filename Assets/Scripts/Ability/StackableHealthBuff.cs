using UnityEngine;

public class StackableHealthBuff : MonoBehaviour
{
    public float healthIncrease = 20f;

    void Start()
    {
        PlayerHealth playerHealth = FindObjectOfType<PlayerHealth>();
        if (playerHealth != null)
        {
            float oldHealth = playerHealth.CurrentHealth;
            playerHealth.AddHealth(healthIncrease);
            Debug.Log($"血量增加{healthIncrease}点！{oldHealth} → {playerHealth.CurrentHealth}");
        }
        Destroy(gameObject);
    }
}