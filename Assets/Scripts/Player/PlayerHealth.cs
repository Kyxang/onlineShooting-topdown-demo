using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float PlayerStartingHealth = 100f;
    [Header("死亡后重启（仅单机 / 未联网生成时生效）")]
    [SerializeField] private bool restartGameOnDeath = true;
    [SerializeField] private float restartDelaySeconds = 2f;

    [Header("复活（单机；若开启上方重启则不会走复活）")]
    [SerializeField] private bool autoRespawn = false;
    [SerializeField] private float respawnDelaySeconds = 3f;
    [Tooltip("留空则不播 Animator Trigger；若有参数请填与 Controller 中一致的名称")]
    [SerializeField] private string respawnAnimatorTrigger = "Respawn";
    [Tooltip("可选：复活后传送位置；不指定则留在原地")]
    [SerializeField] private Transform respawnPoint;

    public bool isPlayerDead = false;
    private bool isHurt = false;

    private float _maxHealth;
    private Coroutine _respawnRoutine;
    private Coroutine _restartRoutine;

    private AudioSource playerAudio;
    public AudioClip playerDeathClip;
    private Animator playerAnim;
    private PlayerMovement playerMovement;
    private Shooting shooting;
    public Text PlayerHP;
    public Image HurtImage;
    public Color FlashColor = new Color(1f, 0f, 0f, 0.2f);

    private void Awake()
    {
        playerAudio = GetComponent<AudioSource>();
        playerAnim = GetComponent<Animator>();
        playerMovement = GetComponent<PlayerMovement>();
        shooting = GetComponentInChildren<Shooting>();
        _maxHealth = PlayerStartingHealth;
    }

    private void Update()
    {
        if (HurtImage == null)
            return;

        if (isHurt)
        {
            HurtImage.color = FlashColor;
            isHurt = false;
        }
        else
        {
            HurtImage.color = Color.Lerp(HurtImage.color, Color.clear, 5f * Time.deltaTime);
        }
    }

    public void TakeDamage(float damage)
    {
        var nobj = GetComponent<NetworkObject>();
        var npc = GetComponent<NetworkPlayerCombat>();
        if (npc != null && nobj != null && nobj.IsSpawned)
            return;

        if (isPlayerDead)
        {
            return;
        }

        isHurt = true;

        PlayerStartingHealth -= damage;

        if (PlayerHP != null)
            PlayerHP.text = PlayerStartingHealth.ToString();

        if (playerAudio != null)
            playerAudio.Play();

        if (PlayerStartingHealth <= 0)
        {
            Death();
        }
    }

    void Death()
    {
        isPlayerDead = true;

        if (playerAudio != null)
        {
            if (playerDeathClip != null)
                playerAudio.clip = playerDeathClip;
            playerAudio.Play();
        }

        if (playerAnim != null)
            playerAnim.SetTrigger("Death");

        if (playerMovement != null)
            playerMovement.enabled = false;
        if (shooting != null)
            shooting.enabled = false;

        if (UsesNetworkedCombat())
            return;

        if (restartGameOnDeath)
        {
            if (_restartRoutine != null)
                StopCoroutine(_restartRoutine);
            _restartRoutine = StartCoroutine(RestartGameAfterDelay());
            return;
        }

        if (ShouldScheduleLocalRespawn())
        {
            if (_respawnRoutine != null)
                StopCoroutine(_respawnRoutine);
            _respawnRoutine = StartCoroutine(RespawnAfterDelay());
        }
    }

    private bool UsesNetworkedCombat()
    {
        var nobj = GetComponent<NetworkObject>();
        var npc = GetComponent<NetworkPlayerCombat>();
        return npc != null && nobj != null && nobj.IsSpawned;
    }

    private IEnumerator RestartGameAfterDelay()
    {
        yield return new WaitForSecondsRealtime(restartDelaySeconds);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        _restartRoutine = null;
    }

    private bool ShouldScheduleLocalRespawn()
    {
        if (!autoRespawn)
            return false;
        if (!ShouldRunLocalRespawn())
            return false;

        var npc = GetComponent<NetworkPlayerCombat>();
        var nobj = GetComponent<NetworkObject>();
        if (npc != null && nobj != null && nobj.IsSpawned)
            return false;

        return true;
    }

    /// <summary>仅更新 UI 用血量数字，不触发死亡/复活逻辑。</summary>
    public void SetHealthDisplayOnly(float value)
    {
        PlayerStartingHealth = value;
        if (PlayerHP != null)
            PlayerHP.text = PlayerStartingHealth.ToString("F0");
    }

    /// <summary>由 <see cref="NetworkPlayerCombat"/> 的 NetworkVariable 回调驱动。</summary>
    public void SyncFromNetworkHealth(float current, float previous)
    {
        SetHealthDisplayOnly(current);

        if (current <= 0f && !isPlayerDead)
            Death();
        else if (current > 0f && isPlayerDead)
            ReviveFromNetworkSync();
    }

    private void ReviveFromNetworkSync()
    {
        isPlayerDead = false;
        if (PlayerHP != null)
            PlayerHP.text = PlayerStartingHealth.ToString("F0");

        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (playerAnim != null && !string.IsNullOrEmpty(respawnAnimatorTrigger))
            playerAnim.SetTrigger(respawnAnimatorTrigger);

        if (!ShouldRunLocalRespawn())
            return;

        if (playerMovement != null)
            playerMovement.enabled = true;
        if (shooting != null)
            shooting.enabled = true;
    }

    private bool ShouldRunLocalRespawn()
    {
        var netObj = GetComponent<NetworkObject>();
        if (netObj == null || !netObj.IsSpawned)
            return true;
        return netObj.IsOwner;
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSecondsRealtime(respawnDelaySeconds);
        Revive();
        _respawnRoutine = null;
    }

    private void Revive()
    {
        isPlayerDead = false;
        PlayerStartingHealth = _maxHealth;
        if (PlayerHP != null)
            PlayerHP.text = PlayerStartingHealth.ToString();

        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (respawnPoint != null)
        {
            transform.SetPositionAndRotation(respawnPoint.position, respawnPoint.rotation);
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        if (playerAnim != null)
        {
            if (!string.IsNullOrEmpty(respawnAnimatorTrigger))
                playerAnim.SetTrigger(respawnAnimatorTrigger);
        }

        if (!ShouldRunLocalRespawn())
            return;

        if (playerMovement != null)
            playerMovement.enabled = true;
        if (shooting != null)
            shooting.enabled = true;
    }

    /// <summary>手动复活（例如 UI 按钮）；仅建议由本地拥有者调用。</summary>
    public void RespawnNow()
    {
        if (!isPlayerDead)
            return;
        if (_respawnRoutine != null)
        {
            StopCoroutine(_respawnRoutine);
            _respawnRoutine = null;
        }

        Revive();
    }

    public void RestartLevel()
    {
        SceneManager.LoadScene(0);
    }

    public float CurrentHealth
    {
        get { return PlayerStartingHealth; }
    }

    public void AlignMaxHealth(float max)
    {
        _maxHealth = max;
    }

    // 添加方便的方法
    public void AddHealth(float amount)
    {
        PlayerStartingHealth += amount;
        if (PlayerHP != null)
        {
            PlayerHP.text = PlayerStartingHealth.ToString();
        }
    }
}