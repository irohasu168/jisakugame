using UnityEngine;

[DefaultExecutionOrder(200)]
public class OverviewCameraCollision : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private Transform pitchPivot;

    [SerializeField]
    private Transform vcamTransform;

    [SerializeField]
    private OverviewCameraController overviewController;

    [Header("Collision")]
    [SerializeField]
    private LayerMask wallLayers;

    [SerializeField, Min(0.01f)]
    private float cameraRadius = 0.4f;

    [SerializeField, Min(0f)]
    private float wallPadding = 0.2f;

    [SerializeField, Min(0.1f)]
    private float minDistance = 1f;

    [SerializeField, Min(0.01f)]
    private float collisionMinimumDistance = 0.2f;

    [SerializeField, Min(0f)]
    private float smoothSpeed = 12f;

    [Header("Debug")]
    [SerializeField]
    private bool showDebugLog = false;

    private float currentDistance;

    private void Awake()
    {
        if (overviewController == null)
        {
            overviewController =
                GetComponent<
                    OverviewCameraController
                >();
        }

        currentDistance =
            GetDesiredDistance();
    }

    private void OnEnable()
    {
        currentDistance =
            GetDesiredDistance();

        ApplyDistance(
            currentDistance
        );
    }

    private void LateUpdate()
    {
        if (pitchPivot == null ||
            vcamTransform == null)
        {
            return;
        }

        float desiredDistance =
            Mathf.Max(
                minDistance,
                GetDesiredDistance()
            );

        float allowedDistance =
            CalculateAllowedDistance(
                desiredDistance
            );

        UpdateCurrentDistance(
            allowedDistance
        );

        ApplyDistance(
            currentDistance
        );
    }

    private float CalculateAllowedDistance(
        float desiredDistance)
    {
        Vector3 origin =
            pitchPivot.position;

        Vector3 direction =
            pitchPivot.TransformDirection(
                Vector3.back
            ).normalized;

        bool hitWall = Physics.SphereCast(
            origin,
            cameraRadius,
            direction,
            out RaycastHit hit,
            desiredDistance,
            wallLayers,
            QueryTriggerInteraction.Ignore
        );

        if (!hitWall)
        {
            return desiredDistance;
        }

        /*
         * è’ìÀíÜÇÕminDistanceÇã≠êßÇµÇ»Ç¢ÅB
         * ï«Ç™ãﬂÇ¢èÍçáÇÕÉJÉÅÉâÇPivotë§Ç÷äÒÇπÇÈÅB
         */
        float allowedDistance = Mathf.Max(
            collisionMinimumDistance,
            hit.distance - wallPadding
        );

        if (showDebugLog)
        {
            Debug.Log(
                $"[OverviewCollision] " +
                $"Hit={hit.collider.name}, " +
                $"HitDistance={hit.distance:F2}, " +
                $"AllowedDistance={allowedDistance:F2}",
                hit.collider
            );
        }

        return allowedDistance;
    }

    private void UpdateCurrentDistance(
        float allowedDistance)
    {
        if (allowedDistance < currentDistance)
        {
            // ï«Ç÷ê⁄ãﬂÇ∑ÇÈèÍçáÇÕë¶éûÇ…îΩâfÇ∑ÇÈ
            currentDistance =
                allowedDistance;

            return;
        }

        if (smoothSpeed <= 0f)
        {
            currentDistance =
                allowedDistance;

            return;
        }

        // ï«Ç©ÇÁó£ÇÍÇΩèÍçáÇæÇØääÇÁÇ©Ç…ñﬂÇ∑
        float interpolation =
            1f - Mathf.Exp(
                -smoothSpeed *
                Time.unscaledDeltaTime
            );

        currentDistance = Mathf.Lerp(
            currentDistance,
            allowedDistance,
            interpolation
        );
    }

    private void ApplyDistance(float newDistance)
    {
        if (vcamTransform == null)
        {
            return;
        }

        Vector3 localPosition =
            vcamTransform.localPosition;

        localPosition.x = 0f;
        localPosition.y = 0f;
        localPosition.z = -newDistance;

        vcamTransform.localPosition =
            localPosition;

        vcamTransform.localRotation =
            Quaternion.identity;
    }

    private float GetDesiredDistance()
    {
        if (overviewController != null)
        {
            return overviewController.BaseDistance;
        }

        if (vcamTransform != null)
        {
            float transformDistance =
                Mathf.Abs(
                    vcamTransform.localPosition.z
                );

            if (transformDistance > 0.001f)
            {
                return transformDistance;
            }
        }

        return minDistance;
    }
}