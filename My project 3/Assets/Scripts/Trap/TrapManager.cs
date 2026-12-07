using System.Collections.Generic;
using UnityEngine;

public class TrapManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TurnController turn;
    [SerializeField] private StageConfig config;
    [SerializeField] private Transform stageRoot;
    [SerializeField] private Transform playerSpawn;
    [SerializeField] private GameObject trapWallPrefab;

    [Header("Trap Settings")]
    [SerializeField, Min(1)] private int trapLifeTurns = 2;
    [SerializeField, Min(0)] private int maxTraps = 3;

    [Header("Spawn Rules")]
    [SerializeField, Min(0f)] private float safeRadius = 3.0f;
    [SerializeField, Min(0f)] private float wallPadding = 1.0f;
    [SerializeField] private float yMin = -1.0f;
    [SerializeField] private float yMax = 1.0f;
    [SerializeField, Min(1)] private int maxSpawnAttempts = 20;

    // 生成済みトラップと残り寿命
    private readonly List<(GameObject go, int life)> traps = new();

    private void Awake()
    {
        if (turn == null)
        {
            turn = FindFirstObjectByType<TurnController>();
        }
    }

    private void OnEnable()
    {
        if (turn != null)
        {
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

    private void HandleTurnEnded()
    {
        // 既存トラップの寿命を更新する
        UpdateTrapLifetimes();

        // 必要な参照がない場合や最大数に達している場合は生成しない
        if (!CanCreateTrap())
        {
            return;
        }

        // 安全な生成位置を探す
        if (!TryFindSafeSpawnPosition(out Vector3 spawnPosition))
        {
            Debug.LogWarning(
                $"[Trap] Failed to find a safe spawn position " +
                $"after {maxSpawnAttempts} attempts.",
                this
            );

            return;
        }

        GameObject trap = Instantiate(
            trapWallPrefab,
            spawnPosition,
            Quaternion.identity,
            stageRoot
        );

        traps.Add((trap, trapLifeTurns));

        Debug.Log(
            $"[Trap] Spawned wall trap at {spawnPosition}",
            trap
        );
    }

    /// <summary>
    /// 既存トラップの寿命を1ターン減らし、
    /// 寿命が0以下になったトラップを削除する。
    /// </summary>
    private void UpdateTrapLifetimes()
    {
        for (int i = traps.Count - 1; i >= 0; i--)
        {
            (GameObject go, int life) trap = traps[i];

            trap.life--;

            if (trap.life <= 0)
            {
                if (trap.go != null)
                {
                    Destroy(trap.go);
                }

                traps.RemoveAt(i);
            }
            else
            {
                traps[i] = trap;
            }
        }
    }

    /// <summary>
    /// 新しいトラップを生成できる状態か確認する。
    /// </summary>
    private bool CanCreateTrap()
    {
        if (trapWallPrefab == null)
        {
            return false;
        }

        if (stageRoot == null)
        {
            return false;
        }

        if (config == null)
        {
            return false;
        }

        return traps.Count < maxTraps;
    }

    /// <summary>
    /// プレイヤーの安全範囲外にある生成位置を探す。
    /// 見つからなかった場合はfalseを返す。
    /// </summary>
    private bool TryFindSafeSpawnPosition(out Vector3 worldPosition)
    {
        for (int attempt = 0;
             attempt < maxSpawnAttempts;
             attempt++)
        {
            Vector3 candidate = FindSpawnPosInsideBox();

            if (IsOutsidePlayerSafeArea(candidate))
            {
                worldPosition = candidate;
                return true;
            }
        }

        worldPosition = default;
        return false;
    }

    /// <summary>
    /// 候補位置がプレイヤーの安全範囲外か確認する。
    /// 高さの差は無視してXZ平面だけで距離を判定する。
    /// </summary>
    private bool IsOutsidePlayerSafeArea(
        Vector3 candidateWorldPosition)
    {
        // Player Spawnが未設定の場合は安全範囲を判定できない
        if (playerSpawn == null)
        {
            return true;
        }

        Vector2 candidatePositionXZ = new Vector2(
            candidateWorldPosition.x,
            candidateWorldPosition.z
        );

        Vector2 playerPositionXZ = new Vector2(
            playerSpawn.position.x,
            playerSpawn.position.z
        );

        float safeRadiusSquared = safeRadius * safeRadius;

        return Vector2.SqrMagnitude(
            candidatePositionXZ - playerPositionXZ
        ) >= safeRadiusSquared;
    }

    /// <summary>
    /// Stage Rootを基準としたステージ範囲内から、
    /// ランダムなワールド座標を取得する。
    /// </summary>
    private Vector3 FindSpawnPosInsideBox()
    {
        Vector3 size = config.boxSize;

        // Paddingによって範囲が負数にならないようにする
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

        // yMinとyMaxが逆でも正常に生成できるようにする
        float minimumY = Mathf.Min(yMin, yMax);
        float maximumY = Mathf.Max(yMin, yMax);

        float localY = Random.Range(
            minimumY,
            maximumY
        );

        Vector3 localPosition = new Vector3(
            localX,
            localY,
            localZ
        );

        // Stage Rootを基準としたローカル座標を
        // ワールド座標へ変換する
        return stageRoot.TransformPoint(localPosition);
    }
}