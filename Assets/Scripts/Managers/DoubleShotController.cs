using UnityEngine;
using System.Collections.Generic;

public class DoubleShotController : MonoBehaviour
{
    [Header("双重射击设置")]
    public int extraBulletCount = 0;     // 额外子弹数量
    public float bulletSpread = 0f;      // 子弹散射角度

    [Header("伤害设置")]
    public bool damageReduction = true;  // 额外子弹伤害减少
    public float extraBulletDamageMultiplier = 0.7f; // 额外子弹伤害比例

    private Shooting shooting;

    void Start()
    {
        shooting = GetComponent<Shooting>();
        if (shooting == null)
        {
            Debug.LogError("DoubleShotController需要Shooting组件！");
        }
    }

    public void AddDoubleShot(int extraBullets, float spread)
    {
        extraBulletCount += extraBullets;
        bulletSpread += spread;
    }

    // 获取所有射击方向（包括主方向和散射方向）
    public List<Quaternion> GetShootingDirections()
    {
        List<Quaternion> directions = new List<Quaternion>();

        // 主方向（正前方）
        directions.Add(Quaternion.identity);

        // 额外子弹的方向
        if (extraBulletCount > 0 && bulletSpread > 0)
        {
            // 如果是偶数个额外子弹，对称分布
            if (extraBulletCount % 2 == 0)
            {
                float startAngle = -(bulletSpread * (extraBulletCount / 2 - 0.5f));
                for (int i = 0; i < extraBulletCount; i++)
                {
                    float angle = startAngle + i * bulletSpread;
                    directions.Add(Quaternion.Euler(0, angle, 0));
                }
            }
            // 如果是奇数个额外子弹，包括正中间
            else
            {
                float startAngle = -(bulletSpread * Mathf.Floor(extraBulletCount / 2));
                for (int i = 0; i < extraBulletCount; i++)
                {
                    float angle = startAngle + i * bulletSpread;
                    directions.Add(Quaternion.Euler(0, angle, 0));
                }
            }
        }

        return directions;
    }

    // 获取对应方向的伤害
    public float GetDamageForDirection(int directionIndex)
    {
        if (directionIndex == 0)
        {
            // 主子弹，全额伤害
            return shooting != null ? shooting.GunDamage : 10f;
        }
        else
        {
            // 额外子弹，减少伤害
            float baseDamage = shooting != null ? shooting.GunDamage : 10f;
            return baseDamage * extraBulletDamageMultiplier;
        }
    }

    // 检查是否有双重射击效果
    public bool HasDoubleShot()
    {
        return extraBulletCount > 0;
    }
}