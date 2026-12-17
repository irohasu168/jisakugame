using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-200)]
public class OverviewCameraPanController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform yawPivot;
    [SerializeField] private Camera referenceCamera;
    [SerializeField] private CameraSwitcher cameraSwitcher;

    [Header("PC Keyboard Movement")]
    [SerializeField] private bool enableKeyboardPan = true;
    [SerializeField, Min(0f)] private float moveSpeed = 10f;
    [SerializeField, Min(0f)] private float fastMoveSpeed = 20f;
    [SerializeField] private KeyCode fastMoveKey = KeyCode.LeftShift;

    [Header("PC Right Mouse Pan")]
    [SerializeField] private bool enableRightMousePan = true;
    [SerializeField, Min(0f)] private float mousePanSensitivity = 0.08f;
    [SerializeField] private bool blockMouseOverUI = true;

    [Header("Mobile Touch Pan")]
    [SerializeField] private bool enableTouchPan = true;
    [SerializeField, Min(0f)] private float touchPanSensitivity = 0.05f;
    [SerializeField] private bool blockTouchOverUI = true;
    [SerializeField, Min(1f)] private float maxTouchDelta = 100f;

    [Header("Mobile Button Movement")]
    [SerializeField] private bool enableMobileButtonMove = true;
    [SerializeField, Min(0f)] private float mobileMoveSpeed = 25f;

    [Header("Movement")]
    [SerializeField] private bool useCameraDirection = true;
    [SerializeField] private bool invertMouseHorizontal = false;
    [SerializeField] private bool invertMouseVertical = false;
    [SerializeField] private bool invertTouchHorizontal = false;
    [SerializeField] private bool invertTouchVertical = false;

    [Header("Smooth Movement")]
    [SerializeField] private bool enableSmoothMovement = true;
    [SerializeField, Min(0.01f)] private float movementSmoothTime = 0.12f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLog = false;

    private bool isRightMouseDragging;
    private Vector2 previousMousePosition;

    private bool isTouchDragging;
    private bool touchBlockedByUI;
    private int activeTouchFingerId = -1;

    private bool mobileUpPressed;
    private bool mobileDownPressed;
    private bool mobileLeftPressed;
    private bool mobileRightPressed;
    private bool mobileFastMovePressed;

    private Vector3 currentMoveVelocity;
    private Vector3 smoothMoveVelocity;
    private Vector3 smoothedMovement;

    private Vector3 pendingMovement;
    private bool suppressInputUntilRelease;

    public bool IsDragging
    {
        get
        {
            return isRightMouseDragging ||
                   isTouchDragging ||
                   mobileUpPressed ||
                   mobileDownPressed ||
                   mobileLeftPressed ||
                   mobileRightPressed ||
                   smoothedMovement.sqrMagnitude > 0.0001f;
        }
    }

    public bool IsRightMouseDragging
    {
        get
        {
            return isRightMouseDragging;
        }
    }

    private void Awake()
    {
        if (yawPivot == null)
        {
            yawPivot = transform;
        }

        if (referenceCamera == null)
        {
            referenceCamera = Camera.main;
        }
    }

    private void OnEnable()
    {
        ResetInputState();
        suppressInputUntilRelease = true;
    }

    private void OnDisable()
    {
        ResetInputState();
    }

    private void Update()
    {
        if (!CanControlOverviewCamera())
        {
            ResetInputState();
            return;
        }

        if (suppressInputUntilRelease)
        {
            if (Input.touchCount == 0 &&
                !Input.GetMouseButton(1) &&
                !Input.GetKey(KeyCode.W) &&
                !Input.GetKey(KeyCode.A) &&
                !Input.GetKey(KeyCode.S) &&
                !Input.GetKey(KeyCode.D))
            {
                suppressInputUntilRelease = false;
            }

            return;
        }

        HandleKeyboardPan();
        HandleRightMousePan();
        HandleTouchPan();
        HandleMobileButtonMove();
        ApplySmoothMovement();
    }

    private bool CanControlOverviewCamera()
    {
        if (yawPivot == null)
        {
            return false;
        }

        if (cameraSwitcher != null &&
            !cameraSwitcher.IsOverviewActive)
        {
            return false;
        }

        return true;
    }

    private void HandleKeyboardPan()
    {
        if (!enableKeyboardPan)
        {
            return;
        }

        Vector2 input = Vector2.zero;

        if (Input.GetKey(KeyCode.W))
            input.y += 1f;

        if (Input.GetKey(KeyCode.S))
            input.y -= 1f;

        if (Input.GetKey(KeyCode.A))
            input.x -= 1f;

        if (Input.GetKey(KeyCode.D))
            input.x += 1f;

        if (input.sqrMagnitude <= 0.001f)
        {
            return;
        }

        input.Normalize();

        bool fastMove =
            Input.GetKey(fastMoveKey) ||
            mobileFastMovePressed;

        float speed =
            fastMove ? fastMoveSpeed : moveSpeed;

        AddMovement(
            input,
            speed * Time.unscaledDeltaTime
        );
    }

    private void HandleRightMousePan()
    {
        if (!enableRightMousePan)
        {
            isRightMouseDragging = false;
            return;
        }

        if (Input.touchCount > 0)
        {
            isRightMouseDragging = false;
            return;
        }

        const int mouseButton = 1;

        if (Input.GetMouseButtonDown(mouseButton))
        {
            if (blockMouseOverUI && IsMouseOverUI())
            {
                return;
            }

            isRightMouseDragging = true;
            previousMousePosition = Input.mousePosition;
        }

        if (Input.GetMouseButton(mouseButton) &&
            isRightMouseDragging)
        {
            Vector2 currentPosition =
                Input.mousePosition;

            Vector2 delta =
                currentPosition - previousMousePosition;

            previousMousePosition = currentPosition;

            if (delta.sqrMagnitude > 0.001f)
            {
                MoveByMouseDelta(delta);
            }
        }

        if (Input.GetMouseButtonUp(mouseButton))
        {
            isRightMouseDragging = false;
        }
    }

    private void MoveByMouseDelta(Vector2 delta)
    {
        float horizontalSign =
            invertMouseHorizontal ? 1f : -1f;

        float verticalSign =
            invertMouseVertical ? 1f : -1f;

        Vector2 input = new Vector2(
            delta.x * horizontalSign,
            delta.y * verticalSign
        );

        AddMovement(
            input,
            mousePanSensitivity
        );
    }

    private void HandleTouchPan()
    {
        if (!enableTouchPan)
        {
            ResetTouchState();
            return;
        }

        if (Input.touchCount != 1)
        {
            ResetTouchState();
            return;
        }

        Touch touch = Input.GetTouch(0);

        if (touch.phase == TouchPhase.Began)
        {
            activeTouchFingerId = touch.fingerId;

            touchBlockedByUI =
                blockTouchOverUI &&
                IsTouchOverUI(touch.fingerId);

            isTouchDragging = !touchBlockedByUI;

            return;
        }

        if (touch.fingerId != activeTouchFingerId)
        {
            return;
        }

        if (touch.phase == TouchPhase.Ended ||
            touch.phase == TouchPhase.Canceled)
        {
            ResetTouchState();
            return;
        }

        if (touchBlockedByUI || !isTouchDragging)
        {
            return;
        }

        if (touch.phase != TouchPhase.Moved)
        {
            return;
        }

        Vector2 delta = Vector2.ClampMagnitude(
            touch.deltaPosition,
            maxTouchDelta
        );

        float horizontalSign =
            invertTouchHorizontal ? 1f : -1f;

        float verticalSign =
            invertTouchVertical ? 1f : -1f;

        Vector2 input = new Vector2(
            delta.x * horizontalSign,
            delta.y * verticalSign
        );

        AddMovement(
            input,
            touchPanSensitivity
        );
    }

    private void HandleMobileButtonMove()
    {
        if (!enableMobileButtonMove)
        {
            return;
        }

        Vector2 input = Vector2.zero;

        if (mobileUpPressed)
            input.y += 1f;

        if (mobileDownPressed)
            input.y -= 1f;

        if (mobileLeftPressed)
            input.x -= 1f;

        if (mobileRightPressed)
            input.x += 1f;

        if (input.sqrMagnitude <= 0.001f)
        {
            return;
        }

        input.Normalize();

        float speed =
            mobileFastMovePressed
                ? fastMoveSpeed
                : mobileMoveSpeed;

        AddMovement(
            input,
            speed * Time.unscaledDeltaTime
        );
    }

    private void AddMovement(Vector2 input, float amount)
    {
        if (yawPivot == null)
        {
            return;
        }

        GetHorizontalDirections(
            out Vector3 right,
            out Vector3 forward
        );

        Vector3 movement =
            right * input.x +
            forward * input.y;

        movement.y = 0f;

        pendingMovement += movement * amount;
    }

    private void ApplySmoothMovement()
    {
        float deltaTime = Time.unscaledDeltaTime;

        if (deltaTime <= 0f)
        {
            return;
        }

        currentMoveVelocity =
            pendingMovement / deltaTime;

        pendingMovement = Vector3.zero;

        if (!enableSmoothMovement)
        {
            MovePivot(currentMoveVelocity * deltaTime);

            smoothedMovement = Vector3.zero;
            smoothMoveVelocity = Vector3.zero;

            return;
        }

        smoothedMovement = Vector3.SmoothDamp(
            smoothedMovement,
            currentMoveVelocity,
            ref smoothMoveVelocity,
            movementSmoothTime,
            Mathf.Infinity,
            deltaTime
        );

        if (currentMoveVelocity.sqrMagnitude < 0.000001f &&
            smoothedMovement.sqrMagnitude < 0.000001f)
        {
            smoothedMovement = Vector3.zero;
            smoothMoveVelocity = Vector3.zero;
            return;
        }

        MovePivot(smoothedMovement * deltaTime);
    }

    private void MovePivot(Vector3 movement)
    {
        if (yawPivot == null)
        {
            return;
        }

        Vector3 nextPosition =
            yawPivot.position + movement;

        nextPosition.y = yawPivot.position.y;

        yawPivot.position = nextPosition;

        if (showDebugLog &&
            movement.sqrMagnitude > 0.0001f)
        {
            Debug.Log(
                $"[OverviewPan] Position={nextPosition}",
                this
            );
        }
    }

    private void GetHorizontalDirections(
        out Vector3 right,
        out Vector3 forward)
    {
        if (useCameraDirection &&
            referenceCamera != null)
        {
            right = referenceCamera.transform.right;
            forward = referenceCamera.transform.forward;
        }
        else
        {
            right = yawPivot.right;
            forward = yawPivot.forward;
        }

        right.y = 0f;
        forward.y = 0f;

        right = right.sqrMagnitude > 0.001f
            ? right.normalized
            : Vector3.right;

        forward = forward.sqrMagnitude > 0.001f
            ? forward.normalized
            : Vector3.forward;
    }

    private bool IsMouseOverUI()
    {
        return EventSystem.current != null &&
               EventSystem.current.IsPointerOverGameObject();
    }

    private bool IsTouchOverUI(int fingerId)
    {
        return EventSystem.current != null &&
               EventSystem.current.IsPointerOverGameObject(fingerId);
    }

    private void ResetTouchState()
    {
        isTouchDragging = false;
        touchBlockedByUI = false;
        activeTouchFingerId = -1;
    }

    private void ResetInputState()
    {
        isRightMouseDragging = false;

        ResetTouchState();
        StopMobileMovement();

        currentMoveVelocity = Vector3.zero;
        smoothMoveVelocity = Vector3.zero;
        smoothedMovement = Vector3.zero;
        pendingMovement = Vector3.zero;
    }

    public void StopAllMovement()
    {
        ResetInputState();
        suppressInputUntilRelease = true;
    }

    public void SetMobileDirection(
        OverviewCameraMoveDirection direction,
        bool pressed)
    {
        switch (direction)
        {
            case OverviewCameraMoveDirection.Up:
                mobileUpPressed = pressed;
                break;

            case OverviewCameraMoveDirection.Down:
                mobileDownPressed = pressed;
                break;

            case OverviewCameraMoveDirection.Left:
                mobileLeftPressed = pressed;
                break;

            case OverviewCameraMoveDirection.Right:
                mobileRightPressed = pressed;
                break;
        }
    }

    public void SetMobileFastMove(bool pressed)
    {
        mobileFastMovePressed = pressed;
    }

    public void StopMobileMovement()
    {
        mobileUpPressed = false;
        mobileDownPressed = false;
        mobileLeftPressed = false;
        mobileRightPressed = false;
        mobileFastMovePressed = false;
    }

    public void SnapToTarget(Transform target)
    {
        if (target == null || yawPivot == null)
        {
            return;
        }

        StopAllMovement();

        Vector3 position = yawPivot.position;

        position.x = target.position.x;
        position.z = target.position.z;

        yawPivot.position = position;
    }
}

public enum OverviewCameraMoveDirection
{
    Up,
    Down,
    Left,
    Right
}