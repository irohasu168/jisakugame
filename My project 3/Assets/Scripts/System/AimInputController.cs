using UnityEngine;
using UnityEngine.EventSystems;

public class AimInputController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform shooter;
    [SerializeField] private AimIndicator aimIndicator;
    [SerializeField] private TurnController turn;
    [SerializeField] private Camera referenceCamera;

    [Header("Tuning")]
    [SerializeField, Min(1f)]
    private float maxDragPixels = 300f;

    [SerializeField, Min(0f)]
    private float minDragPixels = 15f;

    [SerializeField, Min(0f)]
    private float maxPower = 30f;

    [Header("Aim Direction")]
    [SerializeField]
    private bool invertDrag = true;

    [SerializeField]
    private bool useCameraDirection = true;

    [Header("Input")]
    [SerializeField]
    private bool enableMouse = true;

    [SerializeField]
    private bool enableTouch = true;

    [SerializeField]
    private bool blockInputOverUI = true;

    [Header("Debug")]
    [SerializeField]
    private bool showDebugLog = false;

    private bool dragging;

    private Vector2 startPos;
    private Vector2 currentPos;

    private int activeFingerId = -1;

    private void Awake()
    {
        dragging = false;

        if (referenceCamera == null)
        {
            referenceCamera = Camera.main;
        }

        if (shooter == null)
        {
            Debug.LogError(
                "[Aim] Shooter is missing.",
                this
            );

            enabled = false;
            return;
        }

        if (turn == null)
        {
            Debug.LogError(
                "[Aim] TurnController is missing.",
                this
            );

            enabled = false;
            return;
        }
    }

    private void OnDisable()
    {
        CancelAim();
    }

    private void Update()
    {
        if (turn == null || shooter == null)
        {
            return;
        }

        if (dragging &&
            turn.State != TurnController.TurnState.InputAim)
        {
            CancelAim();
            return;
        }

        if (Input.touchCount > 0)
        {
            if (enableTouch)
            {
                HandleTouch();
            }
            else
            {
                CancelAim();
            }

            return;
        }

        if (enableMouse)
        {
            HandleMouse();
        }
    }

    private void HandleMouse()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (blockInputOverUI && IsMouseOverUI())
            {
                return;
            }

            Begin(Input.mousePosition);
        }

        if (!dragging)
        {
            return;
        }

        currentPos = Input.mousePosition;

        if (Input.GetMouseButtonUp(0))
        {
            End(currentPos);
            return;
        }

        if (Input.GetMouseButton(0))
        {
            Move(currentPos);
            return;
        }

        CancelAim();
    }

    private void HandleTouch()
    {
        if (Input.touchCount != 1)
        {
            CancelAim();
            return;
        }

        Touch touch = Input.GetTouch(0);

        if (touch.phase == TouchPhase.Began)
        {
            if (blockInputOverUI &&
                IsTouchOverUI(touch.fingerId))
            {
                return;
            }

            activeFingerId = touch.fingerId;

            Begin(touch.position);
            return;
        }

        if (!dragging ||
            touch.fingerId != activeFingerId)
        {
            return;
        }

        switch (touch.phase)
        {
            case TouchPhase.Moved:
                Move(touch.position);
                break;

            case TouchPhase.Stationary:
                Move(touch.position);
                break;

            case TouchPhase.Ended:
                End(touch.position);
                break;

            case TouchPhase.Canceled:
                CancelAim();
                break;
        }
    }

    private void Begin(Vector2 position)
    {
        if (turn.State != TurnController.TurnState.InputAim)
        {
            return;
        }

        dragging = true;

        startPos = position;
        currentPos = position;

        Vector3 forward = GetFallbackDirection();

        if (aimIndicator != null)
        {
            aimIndicator.SetVisible(true);

            aimIndicator.UpdateIndicator(
                shooter.position,
                forward,
                0f
            );
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"[Aim] Begin: {startPos}",
                this
            );
        }
    }

    private void Move(Vector2 position)
    {
        if (!dragging)
        {
            return;
        }

        currentPos = position;

        Vector2 drag = currentPos - startPos;

        float dragLength = Mathf.Clamp(
            drag.magnitude,
            0f,
            maxDragPixels
        );

        float power01 =
            dragLength / maxDragPixels;

        Vector3 direction =
            ComputeAimDirectionFromDrag(drag);

        if (aimIndicator != null)
        {
            aimIndicator.UpdateIndicator(
                shooter.position,
                direction,
                power01
            );
        }
    }

    private void End(Vector2 releasePosition)
    {
        if (!dragging)
        {
            return;
        }

        currentPos = releasePosition;

        Vector2 drag = currentPos - startPos;

        float dragMagnitude = drag.magnitude;

        dragging = false;
        activeFingerId = -1;

        if (aimIndicator != null)
        {
            aimIndicator.SetVisible(false);
        }

        if (dragMagnitude < minDragPixels)
        {
            if (showDebugLog)
            {
                Debug.Log(
                    "[Aim] Drag too short.",
                    this
                );
            }

            return;
        }

        if (turn == null ||
            turn.State != TurnController.TurnState.InputAim)
        {
            return;
        }

        float dragLength = Mathf.Clamp(
            dragMagnitude,
            0f,
            maxDragPixels
        );

        float power01 =
            dragLength / maxDragPixels;

        float power = power01 * maxPower;

        Vector3 direction =
            ComputeAimDirectionFromDrag(drag);

        turn.SetAim(direction, power);
        turn.ConfirmAim();

        if (showDebugLog)
        {
            Debug.Log(
                $"[Aim] Confirmed " +
                $"InvertDrag={invertDrag}, " +
                $"Power={power:F2}, " +
                $"Direction={direction}",
                this
            );
        }
    }

    private Vector3 ComputeAimDirectionFromDrag(Vector2 drag)
    {
        if (drag.sqrMagnitude <= 0.0001f)
        {
            return GetFallbackDirection();
        }

        Vector2 aimDrag = invertDrag ? -drag : drag;

        Transform directionTransform = shooter;

        if (useCameraDirection && referenceCamera != null)
        {
            directionTransform = referenceCamera.transform;
        }

        Vector3 forward = directionTransform.forward;
        Vector3 right = directionTransform.right;

        forward.y = 0f;
        right.y = 0f;

        if (forward.sqrMagnitude <= 0.0001f)
        {
            forward = Vector3.forward;
        }

        forward.Normalize();

        if (right.sqrMagnitude <= 0.0001f)
        {
            right = Vector3.Cross(
                Vector3.up,
                forward
            );
        }

        right.Normalize();

        Vector3 direction =
            right * aimDrag.x +
            forward * aimDrag.y;

        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            return GetFallbackDirection();
        }

        return direction.normalized;
    }

    private Vector3 GetFallbackDirection()
    {
        Transform directionTransform = shooter;

        if (useCameraDirection && referenceCamera != null)
        {
            directionTransform = referenceCamera.transform;
        }

        Vector3 forward = directionTransform.forward;

        forward.y = 0f;

        if (forward.sqrMagnitude <= 0.0001f)
        {
            forward = shooter.forward;
            forward.y = 0f;
        }

        if (forward.sqrMagnitude <= 0.0001f)
        {
            forward = Vector3.forward;
        }

        return forward.normalized;
    }

    private void CancelAim()
    {
        dragging = false;
        activeFingerId = -1;

        if (aimIndicator != null)
        {
            aimIndicator.SetVisible(false);
        }
    }

    private bool IsMouseOverUI()
    {
        return EventSystem.current != null &&
               EventSystem.current.IsPointerOverGameObject();
    }

    private bool IsTouchOverUI(int fingerId)
    {
        return EventSystem.current != null &&
               EventSystem.current.IsPointerOverGameObject(
                   fingerId
               );
    }
}