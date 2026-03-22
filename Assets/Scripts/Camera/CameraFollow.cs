using Unity.Netcode;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    private Transform target;
    private Vector3 offset;
    private bool offsetInitialized;

    [SerializeField] private float smoothing = 5f;

    private void TryBindTarget()
    {
        var nm = NetworkManager.Singleton;
        if (nm != null && nm.IsListening && nm.LocalClient != null && nm.LocalClient.PlayerObject != null)
        {
            Transform desired = nm.LocalClient.PlayerObject.transform;
            if (target != desired)
            {
                target = desired;
                offsetInitialized = false;
            }

            return;
        }

        if (target == null)
        {
            var tagged = GameObject.FindGameObjectWithTag("Player");
            if (tagged != null)
                target = tagged.transform;
        }
    }

    private void LateUpdate()
    {
        TryBindTarget();
        if (target == null)
            return;

        if (!offsetInitialized)
        {
            offset = transform.position - target.position;
            offsetInitialized = true;
        }

        transform.position = Vector3.Lerp(transform.position, offset + target.position, Time.deltaTime * smoothing);
    }
}

