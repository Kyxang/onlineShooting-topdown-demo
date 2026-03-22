using UnityEngine;
using System.Collections;

public class DoubleShotVisualEffect : MonoBehaviour
{
    [Header("视觉特效")]
    public Color mainBulletColor = Color.white;
    public Color extraBulletColor = Color.yellow;
    public float extraBulletWidth = 0.015f;

    [Header("粒子效果")]
    public ParticleSystem muzzleFlashPrefab;
    public float muzzleFlashScale = 0.5f;

    private Shooting shooting;
    private DoubleShotController doubleShotController;
    private ParticleSystem[] muzzleFlashes;

    void Start()
    {
        shooting = GetComponent<Shooting>();
        doubleShotController = GetComponent<DoubleShotController>();

        if (doubleShotController == null)
        {
            Debug.LogWarning("DoubleShotVisualEffect需要DoubleShotController组件");
            return;
        }

        // 创建枪口火焰效果
        CreateMuzzleFlashes();
    }

    void CreateMuzzleFlashes()
    {
        // 最多创建5个枪口火焰
        muzzleFlashes = new ParticleSystem[5];
        for (int i = 0; i < muzzleFlashes.Length; i++)
        {
            if (muzzleFlashPrefab != null)
            {
                muzzleFlashes[i] = Instantiate(muzzleFlashPrefab, transform);
                muzzleFlashes[i].transform.localPosition = Vector3.zero;
                muzzleFlashes[i].transform.localScale = Vector3.one * muzzleFlashScale;
                muzzleFlashes[i].gameObject.SetActive(false);
            }
        }
    }

    // 这个方法在射击时被调用
    public void OnShoot(Vector3[] directions)
    {
        StartCoroutine(ShowMuzzleFlashes(directions));
        StartCoroutine(ShowTrailEffect());
    }

    private IEnumerator ShowMuzzleFlashes(Vector3[] directions)
    {
        for (int i = 0; i < Mathf.Min(directions.Length, muzzleFlashes.Length); i++)
        {
            if (muzzleFlashes[i] != null)
            {
                muzzleFlashes[i].gameObject.SetActive(true);
                muzzleFlashes[i].transform.rotation = Quaternion.LookRotation(directions[i]);
                muzzleFlashes[i].Play();

                // 额外子弹的枪口火焰用不同颜色
                if (i > 0)
                {
                    var main = muzzleFlashes[i].main;
                    main.startColor = extraBulletColor;
                }
            }
        }

        yield return new WaitForSeconds(0.1f);

        // 隐藏枪口火焰
        foreach (var flash in muzzleFlashes)
        {
            if (flash != null)
            {
                flash.gameObject.SetActive(false);
            }
        }
    }

    private IEnumerator ShowTrailEffect()
    {
        // 创建子弹拖尾效果
        for (int i = 0; i < 3; i++) // 创建3个拖尾点
        {
            GameObject trailPoint = new GameObject($"TrailPoint_{i}");
            trailPoint.transform.position = transform.position;
            trailPoint.transform.Translate(Vector3.forward * i * 0.5f);

            // 添加拖尾效果
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.transform.SetParent(trailPoint.transform);
            sphere.transform.localPosition = Vector3.zero;
            sphere.transform.localScale = Vector3.one * 0.05f;

            Renderer renderer = sphere.GetComponent<Renderer>();
            renderer.material.color = i == 0 ? mainBulletColor : extraBulletColor;

            Destroy(trailPoint, 0.1f);

            yield return new WaitForSeconds(0.02f);
        }
    }
}