using UnityEngine;

public class StackableDamageBuff : MonoBehaviour
{
    public float damageIncrease = 5f;

    void Start()
    {
        Shooting shooting = FindObjectOfType<Shooting>();
        if (shooting != null)
        {
            float oldDamage = shooting.GunDamage;
            shooting.AddDamage(damageIncrease);
            Debug.Log($"ÉËº¦Ôö¼Ó{damageIncrease}µã£¡{oldDamage} ¡ú {shooting.GunDamage}");
        }
        Destroy(gameObject);
    }
}