using System.Collections.Generic;
using UnityEngine;

public class TrapManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private TurnController turn;

    [SerializeField]
    private StageConfig config;

    [SerializeField]
    private Transform stageRoot;

    [SerializeField]
    private Transform playerTransform;

    [SerializeField]
    private Transform playerSpawn;

    [SerializeField]
    private GameObject trapWallPrefab;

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

    [Header("Startup Safety")]
    [SerializeField]
    private bool allowSpawnOnStart = false;

    [SerializeField, Min(0f)]
    private float spawnEnableDelay = 1f;

    [Tooltip("ゲーム開始後、指定回数のターン終了まではトラップを生成しません。")]
    [SerializeField, Min(0)]
    private int blockedTurnEndCount = 1;

    [Header("Debug")]
    [SerializeField]
    private bool showDebugLog = true;

    private readonly List<(GameObject go, int life)> traps = new();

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
            // 二重登録を防止する
            turn.OnTurnEnded -= HandleTurnEnded;
            turn.OnTurnEnded += HandleTurnEnded;
        }
        else if (showDebugLog)
        {
            Debug.LogWarning(
                "[Trap] TurnControllerが見つかりません。",
                this
            );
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

        // 既存トラップの寿命は毎ターン更新する
        UpdateTrapLifetimes();

        // ゲーム開始直後の指定回数は生成しない
        if (receivedTurnEndCount <= blockedTurnEndCount)
        {
            if (showDebugLog)
            {
                Debug.Log(
                    $"[Trap] Startup turn blocked. " +
                    $"TurnEnd={receivedTurnEndCount}/" +
                    $"{blockedTurnEndCount}",
                    this
                );
            }

            return;
        }

        if (!CanSpawnNow())
        {
            if (showDebugLog)
            {
                Debug.Log(
                    "[Trap] Spawning is currently disabled.",
                    this
                );
            }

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
                    "[Trap] プレイヤーとリスポーン地点から" +
                    "十分に離れた生成位置が見つからなかったため、" +
                    "このターンの生成を中止しました。",
                    this
                );
            }

            return;
        }

        GameObject trap = Instantiate(
            trapWallPrefab,
            spawnPosition,
            Quaternion.identity,
            stageRoot
        );

        traps.Add(
            (trap, trapLifeTurns)
        );

        if (showDebugLog)
        {
            Debug.Log(
                $"[Trap] Spawned wall trap at " +
                $"{spawnPosition}. " +
                $"Count={traps.Count}/{maxTraps}",
                trap
            );
        }
    }

    private bool CanSpawnNow()
    {
        if (!isSpawnEnabled)
        {
            return false;
        }

        if (Time.unscaledTime < spawnEnableTime)
        {
            return false;
        }

        return true;
    }

    private bool CanCreateTrap()
    {
        if (trapWallPrefab == null)
        {
            if (showDebugLog)
            {
                Debug.LogWarning(
                    "[Trap] Trap Wall Prefabが未設定です。",
                    this
                );
            }

            return false;
        }

        if (stageRoot == null)
        {
            if (showDebugLog)
            {
                Debug.LogWarning(
                    "[Trap] Stage Rootが未設定です。",
                    this
                );
            }

            return false;
        }

        if (config == null)
        {
            if (showDebugLog)
            {
                Debug.LogWarning(
                    "[Trap] Stage Configが未設定です。",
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
                    "[Trap] Player TransformとPlayer Spawnが" +
                    "両方とも未設定です。生成を中止します。",
                    this
                );
            }

            return false;
        }

        if (maxTraps <= 0)
        {
            return false;
        }

        return traps.Count < maxTraps;
    }

    private void UpdateTrapLifetimes()
    {
        for (int i = traps.Count - 1;
             i >= 0;
             i--)
        {
            (GameObject go, int life) trap =
                traps[i];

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
            Vector3 candidate =
                FindSpawnPosInsideBox();

            if (!IsOutsideAllSafeAreas(candidate))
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
        Vector3 candidateWorldPosition)
    {
        float requiredRadius =
            safeRadius + blockExtraRadius;

        // 現在のプレイヤー位置を避ける
        if (playerTransform != null &&
            IsInsideSafeArea(
                candidateWorldPosition,
                playerTransform.position,
                requiredRadius))
        {
            return false;
        }

        // リスポーン地点を常に避ける
        if (playerSpawn != null &&
            IsInsideSafeArea(
                candidateWorldPosition,
                playerSpawn.position,
                requiredRadius))
        {
            return false;
        }

        return true;
    }

    private bool IsInsideSafeArea(
        Vector3 candidatePosition,
        Vector3 safeAreaCenter,
        float requiredRadius)
    {
        // 高さの違いを無視してXZ平面で判定する
        Vector2 candidateXZ =
            new Vector2(
                candidatePosition.x,
                candidatePosition.z
            );

        Vector2 centerXZ =
            new Vector2(
                safeAreaCenter.x,
                safeAreaCenter.z
            );

        float requiredRadiusSquared =
            requiredRadius * requiredRadius;

        return Vector2.SqrMagnitude(
            candidateXZ - centerXZ
        ) < requiredRadiusSquared;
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

        float minimumY =
            Mathf.Min(yMin, yMax);

        float maximumY =
            Mathf.Max(yMin, yMax);

        float localX = Random.Range(
            -halfWidth,
            halfWidth
        );

        float localY = Random.Range(
            minimumY,
            maximumY
        );

        float localZ = Random.Range(
            -halfDepth,
            halfDepth
        );

        Vector3 localPosition =
            new Vector3(
                localX,
                localY,
                localZ
            );

        // Stage Rootを基準とした座標へ変換する
        return stageRoot.TransformPoint(
            localPosition
        );
    }

    public void EnableTrapSpawning()
    {
        isSpawnEnabled = true;

        spawnEnableTime =
            Time.unscaledTime + spawnEnableDelay;

        if (showDebugLog)
        {
            Debug.Log(
                $"[Trap] Spawning enabled. " +
                $"Delay={spawnEnableDelay:F2}s",
                this
            );
        }
    }

    public void DisableTrapSpawning()
    {
        isSpawnEnabled = false;

        if (showDebugLog)
        {
            Debug.Log(
                "[Trap] Spawning disabled.",
                this
            );
        }
    }

    public void ResetTrapManager()
    {
        DisableTrapSpawning();

        receivedTurnEndCount = 0;

        ClearAllTraps();
    }

    public void ClearAllTraps()
    {
        for (int i = traps.Count - 1;
             i >= 0;
             i--)
        {
            if (traps[i].go != null)
            {
                Destroy(traps[i].go);
            }
        }

        traps.Clear();

        if (showDebugLog)
        {
            Debug.Log(
                "[Trap] All traps cleared.",
                this
            );
        }
    }

    public void SetPlayerTransform(
        Transform newPlayerTransform)
    {
        playerTransform =
            newPlayerTransform;
    }

    public void SetPlayerSpawn(
        Transform newPlayerSpawn)
    {
        playerSpawn =
            newPlayerSpawn;
    }

    public void ResetStartupTurnCounter()
    {
        receivedTurnEndCount = 0;

        if (showDebugLog)
        {
            Debug.Log(
                "[Trap] Startup turn counter reset.",
                this
            );
        }
    }
}