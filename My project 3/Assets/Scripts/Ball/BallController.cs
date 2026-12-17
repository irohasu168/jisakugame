using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BallController : MonoBehaviour
{
    public event Action OnShotStopped;

    [Header("Launch Settings")]
    [SerializeField, Min(0.1f)]
    private float shotSpeedMultiplier = 1f;

    [SerializeField, Min(0.1f)]
    private float maxLaunchSpeed = 45f;

    [Header("Stop Conditions")]
    [SerializeField, Min(0f)]
    private float minShotTime = 0.5f;

    [SerializeField, Min(0.1f)]
    private float maxShotTime = 7f;

    [SerializeField, Min(0f)]
    private float stopSpeedThreshold = 0.2f;

    [SerializeField, Min(1)]
    private int maxBounces = 40;

    [Header("Debug")]
    [SerializeField]
    private KeyCode forceEndKey = KeyCode.F10;

    [SerializeField]
    private bool logState = false;

    [SerializeField]
    private BallVisibility ballVisibility;

    private Rigidbody rb;

    private bool running;
    private float timer;
    private int bounceCount;

    private float nextStateLogTime;

    public bool IsRunning
    {
        get
        {
            return running;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (ballVisibility == null)
        {
            ballVisibility = GetComponent<BallVisibility>();
        }

        SetIdle();
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (running && Input.GetKeyDown(forceEndKey))
        {
            Debug.Log(
                "[Ball] Force stop.",
                this
            );

            StopShot();
        }
#endif
    }

    public void Launch(Vector3 dir, float power)
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        if (rb == null)
        {
            Debug.LogError(
                "[Ball] Rigidbody is missing.",
                this
            );

            return;
        }

        if (running)
        {
            Debug.LogWarning(
                "[Ball] Shot is already running.",
                this
            );

            return;
        }

        if (dir.sqrMagnitude <= 0.0001f)
        {
            Debug.LogWarning(
                "[Ball] Invalid launch direction.",
                this
            );

            return;
        }

        if (power <= 0f)
        {
            Debug.LogWarning(
                "[Ball] Launch power must be positive.",
                this
            );

            return;
        }

        if (ballVisibility != null)
        {
            ballVisibility.Show();
        }

        Vector3 launchDirection = dir.normalized;

        float launchSpeed = CalculateLaunchSpeed(power);

        rb.isKinematic = false;
        rb.detectCollisions = true;

        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.WakeUp();

        timer = 0f;
        bounceCount = 0;
        nextStateLogTime = 1f;

        running = true;

        rb.velocity = launchDirection * launchSpeed;

        if (logState)
        {
            Debug.Log(
                $"[Ball] Launch " +
                $"Power={power:F2}, " +
                $"Multiplier={shotSpeedMultiplier:F2}, " +
                $"Speed={launchSpeed:F2}, " +
                $"Direction={launchDirection}",
                this
            );
        }
    }

    private float CalculateLaunchSpeed(float power)
    {
        float multiplier = Mathf.Max(
            0.1f,
            shotSpeedMultiplier
        );

        float maximumSpeed = Mathf.Max(
            0.1f,
            maxLaunchSpeed
        );

        float calculatedSpeed =
            Mathf.Max(0f, power) * multiplier;

        return Mathf.Min(
            calculatedSpeed,
            maximumSpeed
        );
    }

    private void FixedUpdate()
    {
        if (!running || rb == null)
        {
            return;
        }

        timer += Time.fixedDeltaTime;

        float speed = rb.velocity.magnitude;

        bool canCheckSpeed =
            timer >= minShotTime;

        bool bySpeed =
            canCheckSpeed &&
            speed < stopSpeedThreshold;

        bool byTime =
            timer >= maxShotTime;

        bool byBounce =
            bounceCount >= maxBounces;

        if (logState && timer >= nextStateLogTime)
        {
            Debug.Log(
                $"[Ball] " +
                $"Time={timer:F2}, " +
                $"Speed={speed:F2}, " +
                $"Bounces={bounceCount}",
                this
            );

            nextStateLogTime += 1f;
        }

        if (bySpeed || byTime || byBounce)
        {
            string reason;

            if (bySpeed)
            {
                reason = "Speed";
            }
            else if (byTime)
            {
                reason = "Time";
            }
            else
            {
                reason = "Bounce";
            }

            if (logState)
            {
                Debug.Log(
                    $"[Ball] Shot stopped by {reason}. " +
                    $"Time={timer:F2}, " +
                    $"Speed={speed:F2}, " +
                    $"Bounces={bounceCount}",
                    this
                );
            }

            StopShot();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!running || collision == null)
        {
            return;
        }

        bounceCount++;

        if (logState)
        {
            Debug.Log(
                $"[Ball] Bounce {bounceCount} " +
                $"with {collision.collider.name}",
                this
            );
        }
    }

    private void StopShot()
    {
        if (!running)
        {
            return;
        }

        running = false;

        SetIdle();

        if (logState)
        {
            Debug.Log(
                $"[Ball] Shot finished. " +
                $"Position={transform.position}, " +
                $"Time={timer:F2}, " +
                $"Bounces={bounceCount}",
                this
            );
        }

        OnShotStopped?.Invoke();
    }

    private void SetIdle()
    {
        if (rb == null)
        {
            return;
        }

        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.isKinematic = true;

        rb.Sleep();
    }
}