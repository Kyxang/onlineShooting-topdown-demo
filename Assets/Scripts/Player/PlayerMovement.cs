using Unity.Netcode;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float speed = 6f;

    // 公共属性，供Buff脚本访问
    public float MoveSpeed
    {
        get { return speed; }
        set { speed = Mathf.Max(0.5f, value); } // 确保最小值
    }

    public float OriginalSpeed { get; private set; }

    private Rigidbody rb;
    private Animator anim;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
        OriginalSpeed = speed; // 保存原始速度
    }

    private void FixedUpdate()
    {
        if (!IsNetworkInputAllowed())
            return;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Move(h, v);
        Rotate();
        AnimChanging(h, v);
    }

    private void Move(float h, float v)
    {
        Vector3 movement = new Vector3(h, 0, v);

        if (movement.magnitude > 1)
            movement.Normalize();

        movement = movement * speed * Time.deltaTime;
        rb.MovePosition(transform.position + movement);
    }

    private void Rotate()
    {
        Ray cameraRay = Camera.main.ScreenPointToRay(Input.mousePosition);
        int floorLayer = LayerMask.GetMask("floor");

        if (Physics.Raycast(cameraRay, out RaycastHit floorHit, 100f, floorLayer))
        {
            Vector3 direction = floorHit.point - transform.position;
            direction.y = 0;

            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                rb.MoveRotation(targetRotation);
            }
        }
    }

    private void AnimChanging(float h, float v)
    {
        bool isWalking = (h != 0 || v != 0);
        anim.SetBool("IsWalking", isWalking);
    }

    // 供Buff脚本使用的方法
    public void AddSpeed(float amount)
    {
        MoveSpeed += amount;
        Debug.Log($"速度增加{amount}，当前速度: {MoveSpeed}");
    }

    public void MultiplySpeed(float multiplier)
    {
        MoveSpeed *= multiplier;
        Debug.Log($"速度乘以{multiplier}，当前速度: {MoveSpeed}");
    }

    public void ResetToOriginalSpeed()
    {
        MoveSpeed = OriginalSpeed;
        Debug.Log($"速度重置为原始值: {MoveSpeed}");
    }

    private bool IsNetworkInputAllowed()
    {
        var netObj = GetComponent<NetworkObject>();
        if (netObj == null || !netObj.IsSpawned)
            return true;
        return netObj.IsOwner;
    }
}