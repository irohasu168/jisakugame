using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-100)]
public class OverviewCameraController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform yawPivot;
    [SerializeField] private Transform pitchPivot;
    [SerializeField] private Transform vcamTransform;
    [SerializeField] private CameraSwitcher cameraSwitcher;

    [Header("Fixed Overview View")]
    [SerializeField] private float defaultPitch = 50f;
    [SerializeField] private float defaultDistance = 15f;
    [SerializeField] private float pitchMin = 25f;
    [SerializeField] private float pitchMax = 55f;
    [SerializeField, Min(0.1f)]
    private float minimumDistance = 3f;

    [Header("Zoom")]
    [SerializeField] private bool enableMouseZoom = true;
    [SerializeField] private bool enablePinchZoom = true;

    [SerializeField, Min(0.1f)]
    private float minZoom = 5f;

    [SerializeField, Min(0.1f)]
    private float maxZoom = 25f;

    [SerializeField, Min(0f)]
    private float mouseZoomSensitivity = 3f;

    [SerializeField, Min(0f)]
    private float pinchZoomSensitivity = 0.02f;

    [SerializeField, Min(0f)]
    private float zoomSmoothSpeed = 10f;

    [Header("Input")]
    [SerializeField] private bool blockZoomOverUI = true;

    [Header("Options")]
    [SerializeField] private bool lockYawRotation = true;
    [SerializeField] private float fixedYaw = 0f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLog = false;

    private float pitch;
    private float baseDistance;
    private float targetDistance;

    private bool pinchBlocked;
    private bool pinchActive;
    private int firstFingerId = -1;
    private int secondFingerId = -1;

    public float BaseDistance
    {
        get
        {
            return baseDistance;
        }
    }

    private void Awake()
    {
        InitializeDefaultView();
    }

    private void OnEnable()
    {
        ResetOverviewView();
        ResetPinchState();
    }

    private void OnDisable()
    {
        ResetPinchState();
    }

    private void Update()
    {
        if (!CanControlCamera())
        {
            ResetPinchState();
            return;
        }

        HandleMouseZoom();
        HandlePinchZoom();
        UpdateZoom();
    }

    private void LateUpdate()
    {
        ApplyBaseRotation();
    }

    private bool CanControlCamera()
    {
        if (cameraSwitcher == null)
        {
            return true;
        }

        return cameraSwitcher.IsOverviewActive;
    }

    private void InitializeDefaultView()
    {
        NormalizeSettings();

        pitch = Mathf.Clamp(
            defaultPitch,
            pitchMin,
            pitchMax
        );

        targetDistance = Mathf.Clamp(
            defaultDistance,
            minZoom,
            maxZoom
        );

        baseDistance = targetDistance;
    }

    private void NormalizeSettings()
    {
        if (pitchMin > pitchMax)
        {
            float temp = pitchMin;
            pitchMin = pitchMax;
            pitchMax = temp;
        }

        minimumDistance = Mathf.Max(
            0.1f,
            minimumDistance
        );

        minZoom = Mathf.Max(
            minimumDistance,
            minZoom
        );

        maxZoom = Mathf.Max(
            minZoom,
            maxZoom
        );
    }

    private void HandleMouseZoom()
    {
        if (!enableMouseZoom)
        {
            return;
        }

        if (Input.touchCount > 0)
        {
            return;
        }

        if (blockZoomOverUI &&
            EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        float scroll = Input.mouseScrollDelta.y;

        if (Mathf.Abs(scroll) < 0.001f)
        {
            return;
        }

        targetDistance -=
            scroll * mouseZoomSensitivity;

        ClampTargetDistance();
    }

    private void HandlePinchZoom()
    {
        if (!enablePinchZoom ||
            Input.touchCount != 2)
        {
            ResetPinchState();
            return;
        }

        Touch firstTouch = Input.GetTouch(0);
        Touch secondTouch = Input.GetTouch(1);

        if (!pinchActive ||
            firstTouch.fingerId != firstFingerId ||
            secondTouch.fingerId != secondFingerId)
        {
            pinchActive = true;

            firstFingerId = firstTouch.fingerId;
            secondFingerId = secondTouch.fingerId;

            pinchBlocked =
                blockZoomOverUI &&
                (IsTouchOverUI(firstFingerId) ||
                 IsTouchOverUI(secondFingerId));

            return;
        }

        if (pinchBlocked)
        {
            return;
        }

        if (firstTouch.phase == TouchPhase.Began ||
            secondTouch.phase == TouchPhase.Began)
        {
            return;
        }

        if (firstTouch.phase == TouchPhase.Ended ||
            secondTouch.phase == TouchPhase.Ended ||
            firstTouch.phase == TouchPhase.Canceled ||
            secondTouch.phase == TouchPhase.Canceled)
        {
            ResetPinchState();
            return;
        }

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

        float currentDistance =
            Vector2.Distance(
                firstTouch.position,
                secondTouch.position
            );

        float pinchDelta =
            currentDistance - previousDistance;

        targetDistance -=
            pinchDelta * pinchZoomSensitivity;

        ClampTargetDistance();
    }

    private void UpdateZoom()
    {
        if (zoomSmoothSpeed <= 0f)
        {
            baseDistance = targetDistance;
            return;
        }

        float interpolation =
            1f - Mathf.Exp(
                -zoomSmoothSpeed *
                Time.unscaledDeltaTime
            );

        baseDistance = Mathf.Lerp(
            baseDistance,
            targetDistance,
            interpolation
        );

        if (Mathf.Abs(baseDistance - targetDistance) < 0.001f)
        {
            baseDistance = targetDistance;
        }
    }

    private void ClampTargetDistance()
    {
        targetDistance = Mathf.Clamp(
            targetDistance,
            minZoom,
            maxZoom
        );

        if (showDebugLog)
        {
            Debug.Log(
                $"[OverviewZoom] Target={targetDistance:F2}",
                this
            );
        }
    }

    private void ApplyBaseRotation()
    {
        if (yawPivot == null ||
            pitchPivot == null)
        {
            return;
        }

        if (lockYawRotation)
        {
            yawPivot.rotation =
                Quaternion.Euler(
                    0f,
                    fixedYaw,
                    0f
                );
        }

        pitchPivot.localRotation =
            Quaternion.Euler(
                pitch,
                0f,
                0f
            );
    }

    public void ResetOverviewView()
    {
        ResetOverviewView(
            defaultPitch,
            defaultDistance
        );
    }

    public void ResetOverviewView(
        float resetPitch,
        float resetDistance)
    {
        NormalizeSettings();

        pitch = Mathf.Clamp(
            resetPitch,
            pitchMin,
            pitchMax
        );

        targetDistance = Mathf.Clamp(
            resetDistance,
            minZoom,
            maxZoom
        );

        baseDistance = targetDistance;

        ResetPinchState();
        ApplyBaseRotation();

        if (showDebugLog)
        {
            Debug.Log(
                $"[OverviewCamera] Reset. " +
                $"Pitch={pitch:F1}, " +
                $"Distance={baseDistance:F1}",
                this
            );
        }
    }

    public void SetBaseDistance(float newDistance)
    {
        NormalizeSettings();

        targetDistance = Mathf.Clamp(
            newDistance,
            minZoom,
            maxZoom
        );

        baseDistance = targetDistance;
    }

    public void SetStageBounds(
        Vector2 minimumXZ,
        Vector2 maximumXZ)
    {
        // ‹«ŠE§ŒÀ‚ÍCameraBoundsLimiter‚ª’S“–‚·‚éB
    }

    private bool IsTouchOverUI(int fingerId)
    {
        return EventSystem.current != null &&
               EventSystem.current.IsPointerOverGameObject(fingerId);
    }

    private void ResetPinchState()
    {
        pinchActive = false;
        pinchBlocked = false;
        firstFingerId = -1;
        secondFingerId = -1;
    }
}