using System.Collections.Generic;
using UnityEngine;

public class TrapManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TurnController turn;
    [SerializeField] private StageConfig config;
    [SerializeField] private Transform stageRoot;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform playerSpawn;
    [SerializeField] private GameObject trapWallPrefab;

    [Header("Trap Settings")]
    [SerializeField, Min(1)]
    private int trapLifeTurns = 2;

    [SerializeField, Min(0)]
    private int maxTraps = 3;

    [Header("Spawn Rules")]
    [SerializeField, Min(0f)]
    private float safeRadius = 6f;

    [SerializeField, Min(0f)]
    private float blockExtraRadius = 2f;

    [SerializeField, Min(0f)]
    private float wallPadding = 1f;

    [SerializeField]
    private float yMin = -1f;

    [SerializeField]
    private float yMax = 1f;

    [SerializeField, Min(1)]
    private int maxSpawnAttempts = 30;

    [Header("3D Spawn")]
    [SerializeField]
    private bool enable3DSpawn = true;

    [SerializeField, Min(0f)]
    private float floorClearance = 1f;

    [SerializeField, Min(0f)]
    private float ceilingClearance = 1f;

    [Header("Overlap Check")]
    [SerializeField]
    private LayerMask blockingLayers = ~0;

    [SerializeField]
    private Vector3 trapHalfExtents =
        new Vector3(0.6f, 0.6f, 0.6f);

    [SerializeField, Min(0f)]
    private float overlapPadding = 0.1f;

    [Header("Startup Safety")]
    [SerializeField]
    private bool allowSpawnOnStart = false;

    [SerializeField, Min(0f)]
    private float spawnEnableDelay = 1f;

    [SerializeField, Min(0)]
    private int blockedTurnEndCount = 1;

    [Header("Debug")]
    [SerializeField]
    private bool showDebugLog = true;

    private readonly List<(GameObject go, int life)> traps =
        new List<(GameObject go, int life)>();

    private bool isSpawnEnabled;
    private float spawnEnableTime;
    private int receivedTurnEndCount;

    private void Awake()
    {
        if (turn == null)
        {
            turn = FindFirstObjectByType<TurnController>();
        }

        isSpawnEnabled = allowSpawnOnStart;
        receivedTurnEndCount = 0;

        if (isSpawnEnabled)
        {
            spawnEnableTime =
                Time.unscaledTime + spawnEnableDelay;
        }
    }

    private void OnEnable()
    {
        if (turn == null)
        {
            turn = FindFirstObjectByType<TurnController>();
        }

        if (turn != null)
        {
            turn.OnTurnEnded -= HandleTurnEnded;
            turn.OnTurnEnded += HandleTurnEnded;
        }
    }

    private void OnDisable()
    {
        if (turn != null)
        {
            turn.OnTurnEnded -= HandleTurnEnded;
        }
    }

    private void OnDestroy()
    {
        if (turn != null)
        {
            turn.OnTurnEnded -= HandleTurnEnded;
        }
    }

    private void HandleTurnEnded()
    {
        receivedTurnEndCount++;

        UpdateTrapLifetimes();

        if (receivedTurnEndCount <= blockedTurnEndCount)
        {
            if (showDebugLog)
            {
                Debug.Log(
                    $"[Trap] Startup turn blocked. " +
                    $"Turn={receivedTurnEndCount}",
                    this
                );
            }

            return;
        }

        if (!CanSpawnNow())
        {
            return;
        }

        if (!CanCreateTrap())
        {
            return;
        }

        if (!TryFindSafeSpawnPosition(
            out Vector3 spawnPosition))
        {
            if (showDebugLog)
            {
                Debug.LogWarning(
                    "[Trap] 安全な生成位置が見つかりません。",
                    this
                );
            }

            return;
        }

        GameObject trap = Instantiate(
            trapWallPrefab,
            spawnPosition,
            stageRoot.rotation,
            stageRoot
        );

        traps.Add((trap, trapLifeTurns));

        if (showDebugLog)
        {
            Debug.Log(
                $"[Trap] Spawned at {spawnPosition}. " +
                $"Count={traps.Count}/{maxTraps}",
                trap
            );
        }
    }

    private bool CanSpawnNow()
    {
        return isSpawnEnabled &&
               Time.unscaledTime >= spawnEnableTime;
    }

    private bool CanCreateTrap()
    {
        if (trapWallPrefab == null ||
            stageRoot == null ||
            config == null)
        {
            if (showDebugLog)
            {
                Debug.LogWarning(
                    "[Trap] 必要な参照が未設定です。",
                    this
                );
            }

            return false;
        }

        if (playerTransform == null &&
            playerSpawn == null)
        {
            if (showDebugLog)
            {
                Debug.LogWarning(
                    "[Trap] PlayerとSpawnが未設定です。",
                    this
                );
            }

            return false;
        }

        return traps.Count < maxTraps;
    }

    private void UpdateTrapLifetimes()
    {
        for (int i = traps.Count - 1; i >= 0; i--)
        {
            var trap = traps[i];

            if (trap.go == null)
            {
                traps.RemoveAt(i);
                continue;
            }

            trap.life--;

            if (trap.life <= 0)
            {
                Destroy(trap.go);
                traps.RemoveAt(i);
            }
            else
            {
                traps[i] = trap;
            }
        }
    }

    private bool TryFindSafeSpawnPosition(
        out Vector3 worldPosition)
    {
        for (int attempt = 0;
             attempt < maxSpawnAttempts;
             attempt++)
        {
            Vector3 candidate = FindSpawnPosInsideBox();

            if (!IsOutsideAllSafeAreas(candidate))
            {
                continue;
            }

            if (!IsInsideStageBounds(candidate))
            {
                continue;
            }

            if (HasBlockingCollider(candidate))
            {
                continue;
            }

            worldPosition = candidate;
            return true;
        }

        worldPosition = default;
        return false;
    }

    private bool IsOutsideAllSafeAreas(
        Vector3 candidate)
    {
        float requiredRadius =
            safeRadius + blockExtraRadius;

        if (playerTransform != null &&
            IsInsideSafeArea(
                candidate,
                playerTransform.position,
                requiredRadius))
        {
            return false;
        }

        if (playerSpawn != null &&
            IsInsideSafeArea(
                candidate,
                playerSpawn.position,
                requiredRadius))
        {
            return false;
        }

        return true;
    }

    private bool IsInsideSafeArea(
        Vector3 candidate,
        Vector3 center,
        float radius)
    {
        Vector2 candidateXZ = new Vector2(
            candidate.x,
            candidate.z
        );

        Vector2 centerXZ = new Vector2(
            center.x,
            center.z
        );

        return Vector2.SqrMagnitude(
            candidateXZ - centerXZ
        ) < radius * radius;
    }

    private bool IsInsideStageBounds(Vector3 worldPosition)
    {
        Vector3 localPosition =
            stageRoot.InverseTransformPoint(worldPosition);

        Vector3 halfSize = config.boxSize * 0.5f;

        float requiredX =
            Mathf.Abs(trapHalfExtents.x) + wallPadding;

        float requiredZ =
            Mathf.Abs(trapHalfExtents.z) + wallPadding;

        if (Mathf.Abs(localPosition.x) >
            halfSize.x - requiredX)
        {
            return false;
        }

        if (Mathf.Abs(localPosition.z) >
            halfSize.z - requiredZ)
        {
            return false;
        }

        float floorY =
            config.floorSurfaceY;

        float ceilingY =
            floorY + config.boxSize.y;

        float minimumY =
            floorY + floorClearance +
            Mathf.Abs(trapHalfExtents.y);

        float maximumY =
            ceilingY - ceilingClearance -
            Mathf.Abs(trapHalfExtents.y);

        return localPosition.y >= minimumY &&
               localPosition.y <= maximumY;
    }

    private bool HasBlockingCollider(Vector3 worldPosition)
    {
        Vector3 halfExtents = new Vector3(
            Mathf.Abs(trapHalfExtents.x),
            Mathf.Abs(trapHalfExtents.y),
            Mathf.Abs(trapHalfExtents.z)
        );

        halfExtents += Vector3.one * overlapPadding;

        Vector3 worldHalfExtents =
            Vector3.Scale(
                halfExtents,
                AbsVector(stageRoot.lossyScale)
            );

        Collider[] overlaps = Physics.OverlapBox(
            worldPosition,
            worldHalfExtents,
            stageRoot.rotation,
            blockingLayers,
            QueryTriggerInteraction.Collide
        );

        foreach (Collider col in overlaps)
        {
            if (col == null)
            {
                continue;
            }

            if (col.transform.IsChildOf(transform) &&
                col.isTrigger)
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private Vector3 AbsVector(Vector3 value)
    {
        return new Vector3(
            Mathf.Abs(value.x),
            Mathf.Abs(value.y),
            Mathf.Abs(value.z)
        );
    }

    private Vector3 FindSpawnPosInsideBox()
    {
        Vector3 size = config.boxSize;

        float halfWidth = Mathf.Max(
            0f,
            size.x * 0.5f - wallPadding
        );

        float halfDepth = Mathf.Max(
            0f,
            size.z * 0.5f - wallPadding
        );

        float localX = Random.Range(
            -halfWidth,
            halfWidth
        );

        float localZ = Random.Range(
            -halfDepth,
            halfDepth
        );

        float minimumY;
        float maximumY;

        if (enable3DSpawn)
        {
            minimumY =
                config.floorSurfaceY +
                floorClearance +
                Mathf.Abs(trapHalfExtents.y);

            maximumY =
                config.floorSurfaceY +
                size.y -
                ceilingClearance -
                Mathf.Abs(trapHalfExtents.y);
        }
        else
        {
            minimumY = Mathf.Min(yMin, yMax);
            maximumY = Mathf.Max(yMin, yMax);
        }

        if (maximumY < minimumY)
        {
            maximumY = minimumY;
        }

        float localY = Random.Range(
            minimumY,
            maximumY
        );

        return stageRoot.TransformPoint(
            new Vector3(localX, localY, localZ)
        );
    }

    public void EnableTrapSpawning()
    {
        isSpawnEnabled = true;

        spawnEnableTime =
            Time.unscaledTime + spawnEnableDelay;
    }

    public void DisableTrapSpawning()
    {
        isSpawnEnabled = false;
    }

    public void ResetTrapManager()
    {
        DisableTrapSpawning();

        receivedTurnEndCount = 0;

        ClearAllTraps();
    }

    public void ClearAllTraps()
    {
        for (int i = traps.Count - 1; i >= 0; i--)
        {
            if (traps[i].go != null)
            {
                traps[i].go.SetActive(false);
                Destroy(traps[i].go);
            }
        }

        traps.Clear();
    }

    public void SetPlayerTransform(Transform newPlayerTransform)
    {
        playerTransform = newPlayerTransform;
    }

    public void SetPlayerSpawn(Transform newPlayerSpawn)
    {
        playerSpawn = newPlayerSpawn;
    }

    public void ResetStartupTurnCounter()
    {
        receivedTurnEndCount = 0;
    }
}