using UnityEngine;

[RequireComponent(typeof(Collider))]
public class SlowZoneGimmick : MonoBehaviour
{
    [Header("Slow")]
    [SerializeField, Range(0f, 1f)]
    private float slowRate = 0.55f;

    [SerializeField, Min(0f)]
    private float minSpeed = 1.5f;

    [Header("Target")]
    [SerializeField]
    private string ballTag = "Ball";

    [Header("Debug")]
    [SerializeField]
    private bool logSlow = true;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();

        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null)
        {
            return;
        }

        if (!IsBall(other))
        {
            return;
        }

        Rigidbody rb = other.attachedRigidbody;

        if (rb == null || rb.isKinematic)
        {
            return;
        }

        ApplySlow(rb);
    }

    private bool IsBall(Collider other)
    {
        if (other.CompareTag(ballTag))
        {
            return true;
        }

        Rigidbody rb = other.attachedRigidbody;

        return rb != null && rb.CompareTag(ballTag);
    }

    private void ApplySlow(Rigidbody rb)
    {
        Vector3 velocity = rb.velocity;

        float originalSpeed = velocity.magnitude;

        if (originalSpeed <= 0.0001f)
        {
            return;
        }

        float rate = Mathf.Clamp01(slowRate);

        float slowedSpeed = originalSpeed * rate;

        float targetSpeed = Mathf.Min(
            originalSpeed,
            Mathf.Max(minSpeed, slowedSpeed)
        );

        if (targetSpeed >= originalSpeed)
        {
            return;
        }

        rb.velocity = velocity.normalized * targetSpeed;

        if (logSlow)
        {
            Debug.Log(
                $"[SlowZone] Before={originalSpeed:F2}, " +
                $"After={targetSpeed:F2}",
                this
            );
        }
    }
}