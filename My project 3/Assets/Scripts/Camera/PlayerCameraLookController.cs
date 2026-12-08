using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(0)]
public class PlayerCameraLookController : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private Transform target;

    [SerializeField]
    private Transform yawPivot;

    [SerializeField]
    private Transform pitchPivot;

    [SerializeField]
    private Transform vcamTransform;

    [Header("Follow")]
    [SerializeField]
    private Vector3 targetOffset =
        new Vector3(0f, 0.6f, 0f);

    [SerializeField, Min(0f)]
    private float followSpeed = 20f;

    [Header("Rotation")]
    [SerializeField, Min(0f)]
    private float mouseRotateSpeed = 0.25f;

    [SerializeField, Min(0f)]
    private float touchRotateSpeed = 0.15f;

    [SerializeField]
    private float pitchMin = -10f;

    [SerializeField]
    private float pitchMax = 55f;

    [Header("Zoom")]
    [SerializeField, Min(0f)]
    private float mouseZoomSpeed = 3f;

    [SerializeField, Min(0f)]
    private float pinchZoomSpeed = 0.025f;

    [SerializeField, Min(0.01f)]
    private float minDistance = 3f;

    [SerializeField, Min(0.01f)]
    private float maxDistance = 10f;

    [Header("Default View")]
    [SerializeField]
    private float defaultPitch = 20f;

    [SerializeField, Min(0.01f)]
    private float defaultDistance = 6f;

    [Header("Collision")]
    [SerializeField]
    private LayerMask wallLayers;

    [SerializeField, Min(0.01f)]
    private float cameraRadius = 0.4f;

    [SerializeField, Min(0f)]
    private float wallPadding = 0.2f;

    [SerializeField, Min(0.01f)]
    private float collisionMinimumDistance = 0.2f;

    [SerializeField, Min(0f)]
    private float collisionReturnSpeed = 12f;

    [Header("Mobile")]
    [SerializeField]
    private bool oneFingerLook = false;

    [SerializeField]
    private bool twoFingerLook = true;

    [SerializeField]
    private bool pinchZoom = true;

    [Header("Options")]
    [SerializeField]
    private bool snapOnEnable = false;

    [Header("Debug")]
    [SerializeField]
    private bool showCollisionDebug = false;

    private float yaw;
    private float pitch;
    private float distance;
    private float currentCollisionDistance;

    private bool initialized;

    private void Awake()
    {
        NormalizeSettings();

        if (yawPivot != null)
        {
            yaw = yawPivot.eulerAngles.y;
        }

        pitch = Mathf.Clamp(
            defaultPitch,
            pitchMin,
            pitchMax
        );

        distance = Mathf.Clamp(
            defaultDistance,
            minDistance,
            maxDistance
        );

        currentCollisionDistance = distance;
        initialized = true;
    }

    private void OnEnable()
    {
        NormalizeSettings();

        if (!initialized)
        {
            pitch = Mathf.Clamp(
                defaultPitch,
                pitchMin,
                pitchMax
            );

            distance = Mathf.Clamp(
                defaultDistance,
                minDistance,
                maxDistance
            );

            initialized = true;
        }

        currentCollisionDistance = distance;

        if (yawPivot != null)
        {
            yaw = yawPivot.eulerAngles.y;
        }

        if (snapOnEnable)
        {
            SnapToTarget();
        }
    }

    private void Update()
    {
        if (!HasRequiredReferences())
        {
            return;
        }

        if (Input.touchCount > 0)
        {
            HandleTouch();
        }
        else
        {
            HandleMouse();
        }
    }

    private void LateUpdate()
    {
        if (!HasRequiredReferences())
        {
            return;
        }

        FollowTarget();
        ApplyRotation();
        UpdateCollisionDistance();
        ApplyCameraDistance();
    }

    private bool HasRequiredReferences()
    {
        return target != null &&
               yawPivot != null &&
               pitchPivot != null &&
               vcamTransform != null;
    }

    private void NormalizeSettings()
    {
        if (pitchMin > pitchMax)
        {
            float oldPitchMin = pitchMin;
            pitchMin = pitchMax;
            pitchMax = oldPitchMin;
        }

        if (minDistance > maxDistance)
        {
            float oldMinDistance = minDistance;
            minDistance = maxDistance;
            maxDistance = oldMinDistance;
        }

        cameraRadius =
            Mathf.Max(0.01f, cameraRadius);

        collisionMinimumDistance =
            Mathf.Max(
                0.01f,
                collisionMinimumDistance
            );
    }

    private void FollowTarget()
    {
        Vector3 targetPosition =
            target.position + targetOffset;

        if (followSpeed <= 0f)
        {
            yawPivot.position = targetPosition;
            return;
        }

        float interpolation =
            1f - Mathf.Exp(
                -followSpeed * Time.deltaTime
            );

        yawPivot.position = Vector3.Lerp(
            yawPivot.position,
            targetPosition,
            interpolation
        );
    }

    public void SnapToTarget()
    {
        if (target == null ||
            yawPivot == null)
        {
            return;
        }

        yawPivot.position =
            target.position + targetOffset;
    }

    private void HandleMouse()
    {
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        if (Input.GetMouseButton(1))
        {
            float horizontalInput =
                Input.GetAxis("Mouse X");

            float verticalInput =
                Input.GetAxis("Mouse Y");

            yaw +=
                horizontalInput *
                mouseRotateSpeed *
                100f;

            pitch -=
                verticalInput *
                mouseRotateSpeed *
                100f;

            pitch = Mathf.Clamp(
                pitch,
                pitchMin,
                pitchMax
            );
        }

        float scroll =
            Input.mouseScrollDelta.y;

        if (Mathf.Abs(scroll) > 0.001f)
        {
            distance -=
                scroll * mouseZoomSpeed;

            distance = Mathf.Clamp(
                distance,
                minDistance,
                maxDistance
            );
        }
    }

    private void HandleTouch()
    {
        if (Input.touchCount == 1)
        {
            if (!oneFingerLook)
            {
                return;
            }

            Touch touch =
                Input.GetTouch(0);

            if (IsTouchOverUI(touch.fingerId))
            {
                return;
            }

            if (touch.phase == TouchPhase.Moved)
            {
                Vector2 delta =
                    touch.deltaPosition;

                yaw +=
                    delta.x * touchRotateSpeed;

                pitch -=
                    delta.y * touchRotateSpeed;

                pitch = Mathf.Clamp(
                    pitch,
                    pitchMin,
                    pitchMax
                );
            }

            return;
        }

        if (Input.touchCount < 2)
        {
            return;
        }

        Touch firstTouch =
            Input.GetTouch(0);

        Touch secondTouch =
            Input.GetTouch(1);

        if (IsTouchOverUI(firstTouch.fingerId) ||
            IsTouchOverUI(secondTouch.fingerId))
        {
            return;
        }

        if (pinchZoom)
        {
            Vector2 previousFirst =
                firstTouch.position -
                firstTouch.deltaPosition;

            Vector2 previousSecond =
                secondTouch.position -
                secondTouch.deltaPosition;

            float previousDistance =
                Vector2.Distance(
                    previousFirst,
                    previousSecond
                );

            float newTouchDistance =
                Vector2.Distance(
                    firstTouch.position,
                    secondTouch.position
                );

            float pinchDelta =
                newTouchDistance -
                previousDistance;

            distance -=
                pinchDelta * pinchZoomSpeed;

            distance = Mathf.Clamp(
                distance,
                minDistance,
                maxDistance
            );
        }

        if (twoFingerLook)
        {
            Vector2 averageDelta =
                (
                    firstTouch.deltaPosition +
                    secondTouch.deltaPosition
                ) * 0.5f;

            yaw +=
                averageDelta.x *
                touchRotateSpeed;

            pitch -=
                averageDelta.y *
                touchRotateSpeed;

            pitch = Mathf.Clamp(
                pitch,
                pitchMin,
                pitchMax
            );
        }
    }

    private void ApplyRotation()
    {
        yawPivot.rotation =
            Quaternion.Euler(
                0f,
                yaw,
                0f
            );

        pitchPivot.localRotation =
            Quaternion.Euler(
                pitch,
                0f,
                0f
            );
    }

    private void UpdateCollisionDistance()
    {
        float allowedDistance =
            CalculateCollisionDistance();

        if (allowedDistance <
            currentCollisionDistance)
        {
            currentCollisionDistance =
                allowedDistance;

            return;
        }

        if (collisionReturnSpeed <= 0f)
        {
            currentCollisionDistance =
                allowedDistance;

            return;
        }

        float interpolation =
            1f - Mathf.Exp(
                -collisionReturnSpeed *
                Time.unscaledDeltaTime
            );

        currentCollisionDistance =
            Mathf.Lerp(
                currentCollisionDistance,
                allowedDistance,
                interpolation
            );
    }

    private float CalculateCollisionDistance()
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
            distance,
            wallLayers,
            QueryTriggerInteraction.Ignore
        );

        if (!hitWall)
        {
            return distance;
        }

        float allowedDistance =
            Mathf.Max(
                collisionMinimumDistance,
                hit.distance - wallPadding
            );

        if (showCollisionDebug)
        {
            Debug.Log(
                $"[PlayerCameraCollision] " +
                $"Hit={hit.collider.name}, " +
                $"AllowedDistance={allowedDistance:F2}",
                hit.collider
            );
        }

        return allowedDistance;
    }

    private void ApplyCameraDistance()
    {
        Vector3 localPosition =
            vcamTransform.localPosition;

        localPosition.x = 0f;
        localPosition.y = 0f;
        localPosition.z =
            -currentCollisionDistance;

        vcamTransform.localPosition =
            localPosition;

        vcamTransform.localRotation =
            Quaternion.identity;
    }

    public void ResetPlayerView()
    {
        NormalizeSettings();

        pitch = Mathf.Clamp(
            defaultPitch,
            pitchMin,
            pitchMax
        );

        distance = Mathf.Clamp(
            defaultDistance,
            minDistance,
            maxDistance
        );

        currentCollisionDistance = distance;

        if (yawPivot != null)
        {
            yaw = yawPivot.eulerAngles.y;
        }

        if (pitchPivot != null)
        {
            pitchPivot.localRotation =
                Quaternion.Euler(
                    pitch,
                    0f,
                    0f
                );
        }

        if (vcamTransform != null)
        {
            ApplyCameraDistance();
        }
    }

    private bool IsTouchOverUI(int fingerId)
    {
        return EventSystem.current != null &&
               EventSystem.current
                   .IsPointerOverGameObject(fingerId);
    }
}