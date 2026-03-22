using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 联机 PvP 射击：<b>状态同步</b>模式下由客户端射线检测后 <see cref="NetworkPlayerCombat.RequestDamageHit"/>（ServerRpc），
/// 血量由服务器 NetworkVariable 同步。<b>帧同步</b>模式下本脚本通常被关闭，伤害由 <see cref="FrameSyncPvPCombat"/> 在服务器按逻辑帧结算。
/// </summary>
public class Shooting : MonoBehaviour
{
    private float time = 0f;
    [SerializeField] private float gapTime = .25f;
    private float displayTime = .2f;

    [SerializeField] private float gunDamage = 10f;
    [SerializeField] private float maxShootDistance = 100f;

    private AudioSource gunAudio;
    private Light gunLight;
    private LineRenderer gunLine;
    private ParticleSystem gunPartical;

    private Ray shootRay;
    private RaycastHit shootHit;
    private PenetrationController penetrationController;
    private DoubleShotController doubleShotController;

    private List<LineRenderer> extraLines = new List<LineRenderer>();

    private NetworkObject _selfNetworkObject;
    private NetworkPlayerCombat _selfCombat;

    private void Awake()
    {
        gunAudio = GetComponent<AudioSource>();
        gunLight = GetComponent<Light>();
        gunLine = GetComponent<LineRenderer>();
        gunPartical = GetComponent<ParticleSystem>();

        penetrationController = GetComponent<PenetrationController>();
        doubleShotController = GetComponent<DoubleShotController>();

        _selfNetworkObject = GetComponentInParent<NetworkObject>();
        _selfCombat = GetComponentInParent<NetworkPlayerCombat>();
    }

    private void Update()
    {
        if (!IsNetworkInputAllowed())
            return;

        if (NetworkingRuntimeSettings.UseFrameSync && IsNetworked())
            return;

        time += Time.deltaTime;

        if (Input.GetButton("Fire1") && time >= gapTime)
        {
            Shoot();
        }

        if (time >= displayTime * gapTime)
        {
            DisableAllLines();
        }
    }

    private bool IsNetworked()
    {
        return _selfNetworkObject != null && _selfNetworkObject.IsSpawned;
    }

    void Shoot()
    {
        time = 0f;

        if (gunAudio != null)
            gunAudio.Play();

        if (gunLight != null)
            gunLight.enabled = true;
        if (gunPartical != null)
            gunPartical.Play();

        if (doubleShotController != null && doubleShotController.HasDoubleShot())
            DoubleShot();
        else
            NormalShoot();
    }

    private void NormalShoot()
    {
        if (gunLine != null)
            gunLine.enabled = true;
        shootRay.origin = transform.position;
        shootRay.direction = transform.forward;

        if (TryResolveHit(shootRay, out shootHit, out NetworkObject victimNo, out PlayerHealth victimHealth))
        {
            if (gunLine != null)
            {
                gunLine.SetPosition(0, transform.position);
                gunLine.SetPosition(1, shootHit.point);
            }

            ApplyDamageToVictim(victimNo, victimHealth, gunDamage, shootHit.point);
        }
        else
        {
            if (gunLine != null)
            {
                gunLine.SetPosition(0, transform.position);
                gunLine.SetPosition(1, transform.position + transform.forward * maxShootDistance);
            }
        }
    }

    private void DoubleShot()
    {
        List<Quaternion> directions = doubleShotController.GetShootingDirections();

        while (extraLines.Count < directions.Count)
            CreateExtraLine();

        for (int i = 0; i < directions.Count; i++)
        {
            Vector3 direction = directions[i] * transform.forward;
            float damage = doubleShotController.GetDamageForDirection(i);

            LineRenderer lineRenderer = (i == 0) ? gunLine : extraLines[i - 1];
            if (lineRenderer != null)
            {
                lineRenderer.enabled = true;
                lineRenderer.SetPosition(0, transform.position);
            }

            shootRay.origin = transform.position;
            shootRay.direction = direction;

            if (penetrationController != null && penetrationController.ShouldPenetrate())
                PenetratingShootForDirection(lineRenderer, damage, direction, i > 0);
            else
                NormalShootForDirection(lineRenderer, damage, direction);

            if (i > 0 && lineRenderer != null)
            {
                lineRenderer.startColor = Color.yellow;
                lineRenderer.endColor = Color.yellow;
            }
        }
    }

    private void NormalShootForDirection(LineRenderer lineRenderer, float damage, Vector3 direction)
    {
        if (TryResolveHit(shootRay, out shootHit, out NetworkObject victimNo, out PlayerHealth victimHealth))
        {
            if (lineRenderer != null)
            {
                lineRenderer.SetPosition(1, shootHit.point);
            }

            ApplyDamageToVictim(victimNo, victimHealth, damage, shootHit.point);
        }
        else
        {
            if (lineRenderer != null)
                lineRenderer.SetPosition(1, transform.position + direction * maxShootDistance);
        }
    }

    private void PenetratingShootForDirection(LineRenderer lineRenderer, float damage, Vector3 direction, bool isExtraBullet)
    {
        List<RaycastHit> hits = penetrationController != null
            ? penetrationController.GetPenetratedHits(shootRay, maxShootDistance)
            : new List<RaycastHit>();

        if (hits.Count > 0)
        {
            if (lineRenderer != null)
                lineRenderer.SetPosition(1, hits[hits.Count - 1].point);

            for (int idx = 0; idx < hits.Count; idx++)
            {
                RaycastHit hit = hits[idx];
                if (!TryGetVictimFromCollider(hit.collider, out NetworkObject victimNo, out PlayerHealth victimHealth))
                    continue;

                float finalDamage = damage * GetPenetrationDamageMultiplier(idx);
                ApplyDamageToVictim(victimNo, victimHealth, finalDamage, hit.point);

                if (!isExtraBullet)
                    ShowPenetrationEffect(hit.point);
            }
        }
        else
        {
            if (lineRenderer != null)
                lineRenderer.SetPosition(1, transform.position + direction * maxShootDistance);
        }
    }

    private bool TryResolveHit(Ray ray, out RaycastHit bestHit, out NetworkObject victimNo, out PlayerHealth victimHealth)
    {
        bestHit = default;
        victimNo = null;
        victimHealth = null;

        RaycastHit[] hits = Physics.RaycastAll(ray.origin, ray.direction, maxShootDistance, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit h in hits)
        {
            if (TryGetVictimFromCollider(h.collider, out victimNo, out victimHealth))
            {
                bestHit = h;
                return true;
            }
        }

        return false;
    }

    private bool TryGetVictimFromCollider(Collider col, out NetworkObject victimNo, out PlayerHealth victimHealth)
    {
        victimNo = null;
        victimHealth = null;

        NetworkObject candidateNo = col.GetComponentInParent<NetworkObject>();
        PlayerHealth ph = col.GetComponentInParent<PlayerHealth>();
        if (ph == null)
            return false;

        if (IsSelfHit(candidateNo, ph.gameObject))
            return false;

        if (candidateNo != null && candidateNo.IsSpawned && candidateNo.GetComponent<NetworkPlayerCombat>() != null)
        {
            victimNo = candidateNo;
            victimHealth = ph;
            return true;
        }

        if (!IsNetworked())
        {
            victimNo = candidateNo;
            victimHealth = ph;
            return true;
        }

        return false;
    }

    private bool IsSelfHit(NetworkObject victimNo, GameObject victimGo)
    {
        if (_selfNetworkObject != null && victimNo != null && _selfNetworkObject.IsSpawned && victimNo.IsSpawned)
            return _selfNetworkObject.NetworkObjectId == victimNo.NetworkObjectId;

        return victimGo.transform.root == transform.root;
    }

    private void ApplyDamageToVictim(NetworkObject victimNo, PlayerHealth victimHealth, float damage, Vector3 hitPoint)
    {
        if (victimHealth == null)
            return;

        if (victimNo != null && victimNo.IsSpawned && victimNo.GetComponent<NetworkPlayerCombat>() != null)
        {
            if (_selfCombat != null && _selfNetworkObject != null && _selfNetworkObject.IsSpawned)
                _selfCombat.RequestDamageHit(victimNo.NetworkObjectId, damage);
            return;
        }

        victimHealth.TakeDamage(damage);
    }

    private void CreateExtraLine()
    {
        GameObject lineObj = new GameObject($"ExtraLine_{extraLines.Count}");
        lineObj.transform.SetParent(transform);
        lineObj.transform.localPosition = Vector3.zero;

        LineRenderer lineRenderer = lineObj.AddComponent<LineRenderer>();
        lineRenderer.startWidth = 0.02f;
        lineRenderer.endWidth = 0.02f;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.startColor = Color.yellow;
        lineRenderer.endColor = Color.yellow;
        lineRenderer.enabled = false;

        extraLines.Add(lineRenderer);
    }

    private void DisableAllLines()
    {
        if (gunLight != null)
            gunLight.enabled = false;
        if (gunLine != null)
            gunLine.enabled = false;

        foreach (LineRenderer line in extraLines)
        {
            if (line != null)
                line.enabled = false;
        }
    }

    private float GetPenetrationDamageMultiplier(int penetrationIndex)
    {
        return Mathf.Max(0.5f, 1f - penetrationIndex * 0.2f);
    }

    private void ShowPenetrationEffect(Vector3 position)
    {
        GameObject effect = new GameObject("PenetrationEffect");
        effect.transform.position = position;

        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.transform.SetParent(effect.transform);
        sphere.transform.localPosition = Vector3.zero;
        sphere.transform.localScale = Vector3.one * 0.1f;

        Renderer renderer = sphere.GetComponent<Renderer>();
        if (renderer != null)
            renderer.material.color = Color.blue;

        Destroy(effect, 0.2f);
    }

    public float GunDamage
    {
        get { return gunDamage; }
        set { gunDamage = value; }
    }

    public float GapTime
    {
        get { return gapTime; }
        set { gapTime = value; }
    }

    public void AddDamage(float amount)
    {
        gunDamage += amount;
    }

    public void IncreaseDamageByPercent(float percent)
    {
        gunDamage *= (1 + percent);
    }

    public void IncreaseFireRate(float amount)
    {
        gapTime = Mathf.Max(0.01f, gapTime - amount);
    }

    public DoubleShotController GetDoubleShotController()
    {
        if (doubleShotController == null)
            doubleShotController = GetComponent<DoubleShotController>();
        return doubleShotController;
    }

    private bool IsNetworkInputAllowed()
    {
        var netObj = GetComponentInParent<NetworkObject>();
        if (netObj == null || !netObj.IsSpawned)
            return true;
        return netObj.IsOwner;
    }
}
