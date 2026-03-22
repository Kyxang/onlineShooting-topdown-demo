using UnityEngine;

public class StackableFireRateBuff : MonoBehaviour
{
    public float rateIncrease = 0.02f;

    void Start()
    {
        Shooting shooting = FindObjectOfType<Shooting>();
        if (shooting != null)
        {
            float oldGapTime = shooting.GapTime;
            shooting.IncreaseFireRate(rateIncrease);
            Debug.Log($"ÉäËÙÌáÉý£¡¼ä¸ô {oldGapTime:F3}s ¡ú {shooting.GapTime:F3}s");
        }
        Destroy(gameObject);
    }
}