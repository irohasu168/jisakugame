using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WarpPortalGimmick : MonoBehaviour
{
    [Header("Warp")]
    [SerializeField]
    private Transform exitPoint;

    [SerializeField, Min(0f)]
    private float exitOffset = 1.5f;

    [SerializeField, Min(0f)]
    private float cooldown = 0.8f;

    [Header("Velocity")]
    [SerializeField]
    private bool preserveSpeed = true;

    [SerializeField]
    private bool useExitDirection = true;

    [SerializeField, Min(0f)]
    private float exitSpeed = 10f;

    [Header("Collision Safety")]
    [SerializeField]
    private bool checkExitCollision = true;

    [SerializeField]
    private LayerMask blockingLayers = ~0;

    [SerializeField, Min(0.01f)]
    private float ballRadius = 0.5f;

    [SerializeField, Min(0f)]
    private float collisionPadding = 0.1f;

    [SerializeField, Min(0)]
    private int maxExitSearchAttempts = 5;

    [SerializeField, Min(0.01f)]
    private float exitSearchStep = 0.5f;

    [Header("Target")]
    [SerializeField]
    private string ballTag = "Ball";

    [Header("Debug")]
    [SerializeField]
    private bool logWarp = true;

    private float lastWarpTime = -999f;

    private static readonly Dictionary<int, float>
        ballCooldownTimes = new Dictionary<int, float>();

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
        if (other == null || exitPoint == null)
        {
            return;
        }

        if (!IsBall(other))
        {
            return;
        }

        Rigidbody rb = other.attachedRigidbody;

        Transform ballTransform =
            rb != null
                ? rb.transform
                : other.transform;

        int ballId = ballTransform.GetInstanceID();

        if (!CanWarp(ballId))
        {
            return;
        }

        Vector3 originalVelocity =
            rb != null
                ? rb.velocity
                : Vector3.zero;

        Vector3 exitDirection =
            exitPoint.forward.normalized;

        if (exitDirection.sqrMagnitude < 0.0001f)
        {
            exitDirection = Vector3.forward;
        }

        if (!TryFindExitPosition(
                ballTransform,
                exitDirection,
                out Vector3 safeExitPosition))
        {
            if (logWarp)
            {
                Debug.LogWarning(
                    "[WarpPortal] oŒû‚ÉˆÀ‘S‚È‹óŠÔ‚ª‚ ‚è‚Ü‚¹‚ñB",
                    this
                );
            }

            return;
        }

        Vector3 newVelocity =
            CalculateExitVelocity(
                originalVelocity,
                exitDirection
            );

        PerformWarp(
            ballTransform,
            rb,
            safeExitPosition,
            newVelocity
        );

        SetCooldownNow();

        float nextWarpTime =
            Time.time + cooldown;

        ballCooldownTimes[ballId] =
            nextWarpTime;

        WarpPortalGimmick pairedPortal =
            exitPoint.GetComponent<WarpPortalGimmick>();

        if (pairedPortal == null)
        {
            pairedPortal =
                exitPoint.GetComponentInParent<WarpPortalGimmick>();
        }

        if (pairedPortal != null)
        {
            pairedPortal.SetCooldownNow();
        }

        if (logWarp)
        {
            Debug.Log(
                $"[WarpPortal] Warped Ball. " +
                $"Exit={safeExitPosition}, " +
                $"Velocity={newVelocity}",
                this
            );
        }
    }

    private bool IsBall(Collider other)
    {
        if (other.CompareTag(ballTag))
        {
            return true;
        }

        Rigidbody rb = other.attachedRigidbody;

        return rb != null &&
               rb.CompareTag(ballTag);
    }

    private bool CanWarp(int ballId)
    {
        if (Time.time - lastWarpTime < cooldown)
        {
            return false;
        }

        if (ballCooldownTimes.TryGetValue(
                ballId,
                out float nextAllowedTime))
        {
            if (Time.time < nextAllowedTime)
            {
                return false;
            }
        }

        return true;
    }

    private bool TryFindExitPosition(
        Transform ballTransform,
        Vector3 exitDirection,
        out Vector3 safePosition)
    {
        Vector3 basePosition =
            exitPoint.position +
            exitDirection * exitOffset;

        if (!checkExitCollision)
        {
            safePosition = basePosition;
            return true;
        }

        float radius =
            ballRadius + collisionPadding;

        for (int attempt = 0;
             attempt <= maxExitSearchAttempts;
             attempt++)
        {
            Vector3 candidate =
                basePosition +
                exitDirection *
                (attempt * exitSearchStep);

            if (IsExitPositionSafe(
                    candidate,
                    radius,
                    ballTransform))
            {
                safePosition = candidate;
                return true;
            }
        }

        safePosition = Vector3.zero;
        return false;
    }

    private bool IsExitPositionSafe(
        Vector3 position,
        float radius,
        Transform ballTransform)
    {
        Collider[] overlaps =
            Physics.OverlapSphere(
                position,
                radius,
                blockingLayers,
                QueryTriggerInteraction.Ignore
            );

        foreach (Collider col in overlaps)
        {
            if (col == null)
            {
                continue;
            }

            if (col.transform == ballTransform ||
                col.transform.IsChildOf(ballTransform))
            {
                continue;
            }

            if (col.transform == transform ||
                col.transform.IsChildOf(transform))
            {
                continue;
            }

            return false;
        }

        return true;
    }

    private Vector3 CalculateExitVelocity(
        Vector3 originalVelocity,
        Vector3 exitDirection)
    {
        float speed =
            preserveSpeed
                ? originalVelocity.magnitude
                : exitSpeed;

        if (useExitDirection)
        {
            return exitDirection * speed;
        }

        if (preserveSpeed)
        {
            return originalVelocity;
        }

        if (originalVelocity.sqrMagnitude > 0.0001f)
        {
            return originalVelocity.normalized * speed;
        }

        return exitDirection * speed;
    }

    private void PerformWarp(
        Transform ballTransform,
        Rigidbody rb,
        Vector3 position,
        Vector3 velocity)
    {
        if (rb != null)
        {
            rb.position = position;

            if (!rb.isKinematic)
            {
                rb.velocity = velocity;
            }

            rb.WakeUp();
        }
        else
        {
            ballTransform.position = position;
        }

        Physics.SyncTransforms();
    }

    public void SetCooldownNow()
    {
        lastWarpTime = Time.time;
    }
}