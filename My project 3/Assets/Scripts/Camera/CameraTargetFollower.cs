using UnityEngine;

[DefaultExecutionOrder(-50)]
public class CameraTargetFollower : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private Transform target;

    [Header("Offset")]
    [SerializeField]
    private Vector3 offset =
        new Vector3(0f, 1.5f, 0f);

    [Header("Follow")]
    [SerializeField, Min(0f)]
    private float followSpeed = 20f;

    [SerializeField]
    private bool snapOnStart = true;

    private void Start()
    {
        if (snapOnStart)
        {
            SnapToTarget();
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 desiredPosition =
            target.position + offset;

        if (followSpeed <= 0f)
        {
            transform.position =
                desiredPosition;

            return;
        }

        float interpolation =
            1f - Mathf.Exp(
                -followSpeed *
                Time.deltaTime
            );

        transform.position =
            Vector3.Lerp(
                transform.position,
                desiredPosition,
                interpolation
            );
    }

    public void SnapToTarget()
    {
        if (target == null)
        {
            return;
        }

        transform.position =
            target.position + offset;

        transform.rotation =
            Quaternion.identity;
    }
}
