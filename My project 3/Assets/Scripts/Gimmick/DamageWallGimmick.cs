using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DamageWallGimmick : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField, Min(0)]
    private int damage = 10;

    [SerializeField, Min(0f)]
    private float damageCooldown = 0.5f;

    [Header("Physics Penalty")]
    [SerializeField]
    private bool enableVelocityPenalty = false;

    [SerializeField, Range(0f, 1f)]
    private float velocityPenaltyRate = 0.35f;

    [SerializeField]
    private bool enableKnockback = false;

    [SerializeField, Min(0f)]
    private float knockbackPower = 1.5f;

    [Header("Target")]
    [SerializeField]
    private string ballTag = "Ball";

    [Header("Debug")]
    [SerializeField]
    private bool logHit = true;

    private float lastDamageTime = -999f;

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
        TryDamage(other, null, "Trigger");
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision == null)
        {
            return;
        }

        TryDamage(
            collision.collider,
            collision,
            "Collision"
        );
    }

    private void TryDamage(
        Collider hitCollider,
        Collision collision,
        string hitType)
    {
        if (hitCollider == null)
        {
            return;
        }

        PlayerHealth playerHealth =
            hitCollider.GetComponentInParent<PlayerHealth>();

        bool isBall =
            hitCollider.CompareTag(ballTag) ||
            (
                playerHealth != null &&
                hitCollider.attachedRigidbody != null
            );

        if (!isBall)
        {
            return;
        }

        if (playerHealth == null)
        {
            if (logHit)
            {
                Debug.LogWarning(
                    "[DamageWall] PlayerHealth not found: " +
                    hitCollider.name,
                    this
                );
            }

            return;
        }

        if (Time.time - lastDamageTime < damageCooldown)
        {
            return;
        }

        Rigidbody rb = hitCollider.attachedRigidbody;

        if (rb != null && !rb.isKinematic)
        {
            ApplyPhysicsPenalty(
                rb,
                hitCollider,
                collision
            );
        }

        playerHealth.ApplyDamage(
            damage,
            "DamageWall"
        );

        lastDamageTime = Time.time;

        if (logHit)
        {
            Debug.Log(
                $"[DamageWall] Type={hitType}, " +
                $"Target={hitCollider.name}, " +
                $"Damage={damage}, " +
                $"HP={playerHealth.CurrentHP}/" +
                $"{playerHealth.MaxHP}",
                this
            );
        }
    }

    private void ApplyPhysicsPenalty(
        Rigidbody rb,
        Collider hitCollider,
        Collision collision)
    {
        if (enableVelocityPenalty)
        {
            rb.velocity *= Mathf.Clamp01(
                velocityPenaltyRate
            );
        }

        if (!enableKnockback || knockbackPower <= 0f)
        {
            return;
        }

        Vector3 knockbackDirection =
            CalculateKnockbackDirection(
                hitCollider,
                collision
            );

        if (knockbackDirection.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        rb.AddForce(
            knockbackDirection * knockbackPower,
            ForceMode.Impulse
        );
    }

    private Vector3 CalculateKnockbackDirection(
        Collider hitCollider,
        Collision collision)
    {
        if (collision != null && collision.contactCount > 0)
        {
            Vector3 normal =
                collision.GetContact(0).normal;

            if (normal.sqrMagnitude > 0.0001f)
            {
                return normal.normalized;
            }
        }

        Vector3 direction =
            hitCollider.bounds.center - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            return Vector3.zero;
        }

        return direction.normalized;
    }
}