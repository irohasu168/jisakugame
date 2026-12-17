using System.Collections;
using System.Reflection;
using UnityEngine;

public class CameraSwitcher : MonoBehaviour
{
    [Header("Cinemachine Virtual Cameras")]
    [SerializeField] private MonoBehaviour overviewCam;
    [SerializeField] private MonoBehaviour playerCam;

    [Header("Overview")]
    [SerializeField] private OverviewCameraController overviewController;
    [SerializeField] private OverviewCameraPanController overviewPanController;
    [SerializeField] private OverviewPivotFollower overviewPivotFollower;
    [SerializeField] private OverviewCameraCollision overviewCameraCollision;
    [SerializeField] private CameraBoundsLimiter overviewBoundsLimiter;

    [Header("Player")]
    [SerializeField] private PlayerCameraLookController playerCameraLookController;

    [Header("Priorities")]
    [SerializeField] private int activePriority = 20;
    [SerializeField] private int inactivePriority = 10;

    [Header("Start")]
    [SerializeField] private bool startWithOverview = true;

    [SerializeField, Min(0)]
    private int initializationWaitFrames = 2;

    [Header("Debug")]
    [SerializeField] private bool showDebugLog = true;

    private PropertyInfo overviewPriorityProperty;
    private PropertyInfo playerPriorityProperty;

    private bool isOverviewActive;
    private bool isInitialized;
    private bool isSwitching;

    public bool IsOverviewActive
    {
        get
        {
            return isOverviewActive;
        }
    }

    private void Awake()
    {
        FindMissingReferences();

        overviewPriorityProperty =
            GetPriorityProperty(overviewCam);

        playerPriorityProperty =
            GetPriorityProperty(playerCam);

        DisableAllCameraControllers();
    }

    private IEnumerator Start()
    {
        int waitFrames =
            Mathf.Max(0, initializationWaitFrames);

        for (int i = 0; i < waitFrames; i++)
        {
            yield return null;
        }

        yield return new WaitForEndOfFrame();

        isInitialized = true;

        if (startWithOverview)
        {
            SwitchToOverview();
        }
        else
        {
            SwitchToPlayer();
        }
    }

    private void FindMissingReferences()
    {
        if (overviewController == null)
        {
            overviewController =
                FindFirstObjectByType<OverviewCameraController>();
        }

        if (overviewPanController == null)
        {
            overviewPanController =
                FindFirstObjectByType<OverviewCameraPanController>();
        }

        if (overviewPivotFollower == null)
        {
            overviewPivotFollower =
                FindFirstObjectByType<OverviewPivotFollower>();
        }

        if (overviewCameraCollision == null)
        {
            overviewCameraCollision =
                FindFirstObjectByType<OverviewCameraCollision>();
        }

        if (overviewBoundsLimiter == null)
        {
            overviewBoundsLimiter =
                FindFirstObjectByType<CameraBoundsLimiter>();
        }

        if (playerCameraLookController == null)
        {
            playerCameraLookController =
                FindFirstObjectByType<PlayerCameraLookController>();
        }
    }

    private void DisableAllCameraControllers()
    {
        if (playerCameraLookController != null)
        {
            playerCameraLookController.enabled = false;
        }

        if (overviewPanController != null)
        {
            overviewPanController.StopAllMovement();
            overviewPanController.enabled = false;
        }

        if (overviewPivotFollower != null)
        {
            overviewPivotFollower.SetFollowEnabled(false);
            overviewPivotFollower.enabled = false;
        }

        if (overviewCameraCollision != null)
        {
            overviewCameraCollision.enabled = false;
        }

        if (overviewBoundsLimiter != null)
        {
            overviewBoundsLimiter.enabled = false;
        }

        if (overviewController != null)
        {
            overviewController.enabled = false;
        }
    }

    public void SwitchToOverview()
    {
        if (isSwitching)
        {
            return;
        }

        isSwitching = true;
        isOverviewActive = true;

        if (playerCameraLookController != null)
        {
            playerCameraLookController.enabled = false;
        }

        if (overviewPanController != null)
        {
            overviewPanController.StopAllMovement();
        }

        if (overviewController != null)
        {
            overviewController.enabled = true;
            overviewController.ResetOverviewView();
        }

        if (overviewPivotFollower != null)
        {
            overviewPivotFollower.enabled = true;
            overviewPivotFollower.SetFollowEnabled(false);
            overviewPivotFollower.SnapToTarget();
        }

        if (overviewBoundsLimiter != null)
        {
            overviewBoundsLimiter.enabled = true;
        }

        if (overviewCameraCollision != null)
        {
            overviewCameraCollision.enabled = true;
        }

        if (overviewPanController != null)
        {
            overviewPanController.enabled = true;
            overviewPanController.StopAllMovement();
        }

        SetPriority(
            overviewCam,
            overviewPriorityProperty,
            activePriority
        );

        SetPriority(
            playerCam,
            playerPriorityProperty,
            inactivePriority
        );

        isSwitching = false;

        if (showDebugLog)
        {
            Debug.Log(
                "[CameraSwitcher] Switched to Overview.",
                this
            );
        }
    }

    public void SwitchToPlayer()
    {
        if (isSwitching)
        {
            return;
        }

        isSwitching = true;
        isOverviewActive = false;

        if (overviewPanController != null)
        {
            overviewPanController.StopAllMovement();
            overviewPanController.enabled = false;
        }

        if (overviewCameraCollision != null)
        {
            overviewCameraCollision.enabled = false;
        }

        if (overviewBoundsLimiter != null)
        {
            overviewBoundsLimiter.enabled = false;
        }

        if (overviewPivotFollower != null)
        {
            overviewPivotFollower.SetFollowEnabled(false);
            overviewPivotFollower.enabled = false;
        }

        if (overviewController != null)
        {
            overviewController.enabled = false;
        }

        if (playerCameraLookController != null)
        {
            playerCameraLookController.enabled = true;
            playerCameraLookController.ResetPlayerView();
            playerCameraLookController.SnapToTarget();
        }

        SetPriority(
            playerCam,
            playerPriorityProperty,
            activePriority
        );

        SetPriority(
            overviewCam,
            overviewPriorityProperty,
            inactivePriority
        );

        isSwitching = false;

        if (showDebugLog)
        {
            Debug.Log(
                "[CameraSwitcher] Switched to Player.",
                this
            );
        }
    }

    public void ToggleCamera()
    {
        if (!isInitialized || isSwitching)
        {
            return;
        }

        if (isOverviewActive)
        {
            SwitchToPlayer();
        }
        else
        {
            SwitchToOverview();
        }
    }

    public void ResetOverviewCamera()
    {
        if (!isInitialized ||
            isSwitching ||
            !isOverviewActive)
        {
            return;
        }

        if (overviewPanController != null)
        {
            overviewPanController.StopAllMovement();
        }

        if (overviewPivotFollower != null)
        {
            overviewPivotFollower.SetFollowEnabled(false);
            overviewPivotFollower.SnapToTarget();
        }

        if (overviewController != null)
        {
            overviewController.ResetOverviewView();
        }

        if (showDebugLog)
        {
            Debug.Log(
                "[CameraSwitcher] Overview camera reset.",
                this
            );
        }
    }

    private PropertyInfo GetPriorityProperty(
        MonoBehaviour cameraComponent)
    {
        if (cameraComponent == null)
        {
            return null;
        }

        return cameraComponent
            .GetType()
            .GetProperty("Priority");
    }

    private void SetPriority(
        MonoBehaviour cameraComponent,
        PropertyInfo priorityProperty,
        int value)
    {
        if (cameraComponent == null)
        {
            Debug.LogWarning(
                "[CameraSwitcher] Virtual Camera参照が未設定です。",
                this
            );

            return;
        }

        if (priorityProperty == null)
        {
            Debug.LogWarning(
                $"[CameraSwitcher] {cameraComponent.name}から" +
                "Priorityプロパティを取得できません。",
                cameraComponent
            );

            return;
        }

        priorityProperty.SetValue(
            cameraComponent,
            value
        );
    }
}