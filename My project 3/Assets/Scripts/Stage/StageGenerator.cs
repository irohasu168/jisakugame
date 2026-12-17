using System;
using System.Collections.Generic;
using UnityEngine;

public class StageGenerator : MonoBehaviour
{
    [Header("Config")]
    [SerializeField]
    private StageConfig config;

    [Header("Hierarchy")]
    [SerializeField]
    private Transform stageRoot;

    [SerializeField]
    private Transform playerSpawn;

    [Header("Wall Prefabs")]
    [SerializeField]
    private GameObject wallVisualStraightPrefab;

    [SerializeField]
    private GameObject wallVisualCornerPrefab;

    [Header("Block Prefabs")]
    [SerializeField]
    private GameObject normalBlockPrefab;

    [SerializeField]
    private GameObject breakableBlockPrefab;

    [Header("Other Prefabs")]
    [SerializeField]
    private GameObject minePrefab;

    [SerializeField]
    private GameObject rescuePrefab;

    [Header("Physics")]
    [SerializeField]
    private PhysicMaterial bounceMaterial;

    [Header("Seed")]
    [SerializeField]
    private int stageSeed = 12345;

    [SerializeField]
    private bool generateOnStart = false;

    [Header("Debug")]
    [SerializeField]
    private bool showDebugLog = true;

    [SerializeField]
    private KeyCode regenerateKey = KeyCode.F8;

    [SerializeField]
    private KeyCode regenerateSameSeedKey = KeyCode.F9;

    private System.Random rng;
    private StageDifficultySetting difficulty;

    private readonly HashSet<Vector3Int> occupied =
        new HashSet<Vector3Int>();

    public Action<int> OnStageGenerated;

    private void Start()
    {
        if (generateOnStart)
        {
            Generate(stageSeed);
        }
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (Input.GetKeyDown(regenerateKey))
        {
            stageSeed = UnityEngine.Random.Range(
                1,
                int.MaxValue
            );

            Generate(stageSeed);
        }

        if (Input.GetKeyDown(regenerateSameSeedKey))
        {
            Generate(stageSeed);
        }
#endif
    }

    public void Generate(int seed)
    {
        if (config == null ||
            stageRoot == null ||
            playerSpawn == null)
        {
            Debug.LogError(
                "[StageGenerator] " +
                "Config / StageRoot / PlayerSpawn is missing.",
                this
            );

            return;
        }

        if (!ValidateConfig())
        {
            return;
        }

        DifficultyManager difficultyManager =
            FindFirstObjectByType<DifficultyManager>();

        GameDifficulty currentDifficulty =
            difficultyManager != null
                ? difficultyManager.CurrentDifficulty
                : config.defaultDifficulty;

        difficulty =
            config.GetDifficultySetting(currentDifficulty);

        if (difficulty == null)
        {
            Debug.LogError(
                "[StageGenerator] Difficulty setting is null.",
                this
            );

            return;
        }

        ClearStage();

        occupied.Clear();

        rng = new System.Random(seed);
        stageSeed = seed;

        if (showDebugLog)
        {
            Debug.Log(
                $"[StageGenerator] Generate " +
                $"Difficulty={currentDifficulty}, Seed={seed}",
                this
            );
        }

        BuildBox(
            config.boxSize,
            config.wallThickness
        );

        PlaceBlocks();
        PlaceMines();
        PlaceRescues();

        if (showDebugLog)
        {
            Debug.Log(
                $"[StageGenerator] Stage Generated. " +
                $"Seed={seed}, Occupied={occupied.Count}",
                this
            );
        }

        OnStageGenerated?.Invoke(seed);
    }

    private bool ValidateConfig()
    {
        if (config.boxSize.x <= 0f ||
            config.boxSize.y <= 0f ||
            config.boxSize.z <= 0f)
        {
            Debug.LogError(
                "[StageGenerator] BoxSize must be positive.",
                this
            );

            return false;
        }

        if (config.gridX <= 0 ||
            config.gridY <= 0 ||
            config.gridZ <= 0)
        {
            Debug.LogError(
                "[StageGenerator] Grid counts must be positive.",
                this
            );

            return false;
        }

        if (config.cellSize.x <= 0f ||
            config.cellSize.y <= 0f ||
            config.cellSize.z <= 0f)
        {
            Debug.LogError(
                "[StageGenerator] CellSize must be positive.",
                this
            );

            return false;
        }

        return true;
    }

    private void ClearStage()
    {
        if (stageRoot == null)
        {
            return;
        }

        for (int i = stageRoot.childCount - 1;
             i >= 0;
             i--)
        {
            GameObject child =
                stageRoot.GetChild(i).gameObject;

            child.SetActive(false);

            if (Application.isPlaying)
            {
                Destroy(child);
            }
            else
            {
                DestroyImmediate(child);
            }
        }
    }

    // ==================================================
    // Stage Box
    // ==================================================

    private float FloorSurfaceY()
    {
        return config.floorSurfaceY;
    }

    private float CeilingSurfaceY()
    {
        return FloorSurfaceY() + config.boxSize.y;
    }

    private float StageCenterY()
    {
        return (
            FloorSurfaceY() +
            CeilingSurfaceY()
        ) * 0.5f;
    }

    private void BuildBox(
        Vector3 size,
        float floorThickness)
    {
        float thickness =
            Mathf.Max(0.01f, floorThickness);

        float floorY =
            FloorSurfaceY() - thickness * 0.5f;

        float ceilingY =
            CeilingSurfaceY() + thickness * 0.5f;

        CreateFloor(
            "Floor",
            new Vector3(0f, floorY, 0f),
            new Vector3(
                size.x,
                thickness,
                size.z
            )
        );

        CreateInvisibleCeilingCollider(
            "CeilingCollider",
            new Vector3(0f, ceilingY, 0f),
            new Vector3(
                size.x,
                thickness,
                size.z
            )
        );

        CreateWallVisuals(size);
        CreateWallColliders(size);
    }

    private void CreateFloor(
        string name,
        Vector3 localPosition,
        Vector3 scale)
    {
        GameObject go =
            GameObject.CreatePrimitive(
                PrimitiveType.Cube
            );

        go.name = name;

        go.transform.SetParent(
            stageRoot,
            false
        );

        go.transform.localPosition =
            localPosition;

        go.transform.localRotation =
            Quaternion.identity;

        go.transform.localScale = scale;

        Collider col =
            go.GetComponent<Collider>();

        if (col != null && bounceMaterial != null)
        {
            col.material = bounceMaterial;
        }
    }

    private void CreateInvisibleCeilingCollider(
        string name,
        Vector3 localPosition,
        Vector3 scale)
    {
        GameObject go = new GameObject(name);

        go.transform.SetParent(
            stageRoot,
            false
        );

        go.transform.localPosition =
            localPosition;

        go.transform.localRotation =
            Quaternion.identity;

        go.transform.localScale = scale;

        BoxCollider col =
            go.AddComponent<BoxCollider>();

        col.isTrigger = false;

        if (bounceMaterial != null)
        {
            col.material = bounceMaterial;
        }
    }

    private void CreateWallVisuals(Vector3 size)
    {
        Transform root =
            CreateRoot("WallVisualRoot");

        float visualHeight =
            Mathf.Max(0.01f, config.wallVisualHeight);

        float visualThickness =
            Mathf.Max(0.01f, config.wallVisualThickness);

        float y =
            FloorSurfaceY() + visualHeight * 0.5f;

        float halfX = size.x * 0.5f;
        float halfZ = size.z * 0.5f;

        CreateWallVisual(
            "WallVisual_North",
            new Vector3(0f, y, halfZ),
            new Vector3(
                size.x,
                visualHeight,
                visualThickness
            ),
            root
        );

        CreateWallVisual(
            "WallVisual_South",
            new Vector3(0f, y, -halfZ),
            new Vector3(
                size.x,
                visualHeight,
                visualThickness
            ),
            root
        );

        CreateWallVisual(
            "WallVisual_Left",
            new Vector3(-halfX, y, 0f),
            new Vector3(
                visualThickness,
                visualHeight,
                size.z
            ),
            root
        );

        CreateWallVisual(
            "WallVisual_Right",
            new Vector3(halfX, y, 0f),
            new Vector3(
                visualThickness,
                visualHeight,
                size.z
            ),
            root
        );

        CreateWallCornerVisual(
            "WallVisual_Corner_FL",
            new Vector3(-halfX, y, halfZ),
            new Vector3(
                visualThickness,
                visualHeight,
                visualThickness
            ),
            root
        );

        CreateWallCornerVisual(
            "WallVisual_Corner_FR",
            new Vector3(halfX, y, halfZ),
            new Vector3(
                visualThickness,
                visualHeight,
                visualThickness
            ),
            root
        );

        CreateWallCornerVisual(
            "WallVisual_Corner_BL",
            new Vector3(-halfX, y, -halfZ),
            new Vector3(
                visualThickness,
                visualHeight,
                visualThickness
            ),
            root
        );

        CreateWallCornerVisual(
            "WallVisual_Corner_BR",
            new Vector3(halfX, y, -halfZ),
            new Vector3(
                visualThickness,
                visualHeight,
                visualThickness
            ),
            root
        );
    }

    private void CreateWallVisual(
        string name,
        Vector3 localPosition,
        Vector3 scale,
        Transform root)
    {
        CreateVisualObject(
            wallVisualStraightPrefab,
            name,
            localPosition,
            scale,
            root
        );
    }

    private void CreateWallCornerVisual(
        string name,
        Vector3 localPosition,
        Vector3 scale,
        Transform root)
    {
        GameObject prefab =
            wallVisualCornerPrefab != null
                ? wallVisualCornerPrefab
                : wallVisualStraightPrefab;

        CreateVisualObject(
            prefab,
            name,
            localPosition,
            scale,
            root
        );
    }

    private void CreateVisualObject(
        GameObject prefab,
        string name,
        Vector3 localPosition,
        Vector3 scale,
        Transform root)
    {
        GameObject go;

        if (prefab != null)
        {
            go = Instantiate(prefab, root);
        }
        else
        {
            go = GameObject.CreatePrimitive(
                PrimitiveType.Cube
            );

            go.transform.SetParent(root, false);
        }

        go.name = name;

        go.transform.localPosition =
            localPosition;

        go.transform.localRotation =
            Quaternion.identity;

        go.transform.localScale = scale;

        RemoveColliders(go);
    }

    private void CreateWallColliders(Vector3 size)
    {
        Transform root =
            CreateRoot("WallColliderRoot");

        float halfX = size.x * 0.5f;
        float halfZ = size.z * 0.5f;

        float colliderHeight =
            Mathf.Max(
                config.wallColliderHeight,
                size.y
            );

        float thickness =
            Mathf.Max(
                0.01f,
                config.wallColliderThickness
            );

        float y = StageCenterY();

        CreateInvisibleWallCollider(
            "WallCollider_North",
            new Vector3(0f, y, halfZ),
            new Vector3(
                size.x,
                colliderHeight,
                thickness
            ),
            root
        );

        CreateInvisibleWallCollider(
            "WallCollider_South",
            new Vector3(0f, y, -halfZ),
            new Vector3(
                size.x,
                colliderHeight,
                thickness
            ),
            root
        );

        CreateInvisibleWallCollider(
            "WallCollider_Left",
            new Vector3(-halfX, y, 0f),
            new Vector3(
                thickness,
                colliderHeight,
                size.z
            ),
            root
        );

        CreateInvisibleWallCollider(
            "WallCollider_Right",
            new Vector3(halfX, y, 0f),
            new Vector3(
                thickness,
                colliderHeight,
                size.z
            ),
            root
        );
    }

    private void CreateInvisibleWallCollider(
        string name,
        Vector3 localPosition,
        Vector3 scale,
        Transform root)
    {
        GameObject go = new GameObject(name);

        go.transform.SetParent(root, false);

        go.transform.localPosition =
            localPosition;

        go.transform.localRotation =
            Quaternion.identity;

        go.transform.localScale = scale;

        BoxCollider col =
            go.AddComponent<BoxCollider>();

        col.isTrigger = false;

        if (bounceMaterial != null)
        {
            col.material = bounceMaterial;
        }

        int layer =
            LayerMask.NameToLayer("StageWall");

        if (layer >= 0)
        {
            go.layer = layer;
        }
    }

    private Transform CreateRoot(string name)
    {
        GameObject root = new GameObject(name);

        root.transform.SetParent(
            stageRoot,
            false
        );

        root.transform.localPosition =
            Vector3.zero;

        root.transform.localRotation =
            Quaternion.identity;

        root.transform.localScale =
            Vector3.one;

        return root.transform;
    }

    private void RemoveColliders(GameObject target)
    {
        if (target == null)
        {
            return;
        }

        Collider[] colliders =
            target.GetComponentsInChildren<Collider>();

        foreach (Collider col in colliders)
        {
            if (col == null)
            {
                continue;
            }

            col.enabled = false;

            if (Application.isPlaying)
            {
                Destroy(col);
            }
            else
            {
                DestroyImmediate(col);
            }
        }
    }

    // ==================================================
    // Grid
    // ==================================================

    private Vector3 GridInnerMin()
    {
        Vector3 size = config.boxSize;

        Vector3 padding = config.gridPadding;

        return new Vector3(
            -size.x * 0.5f + padding.x,
            FloorSurfaceY() + padding.y,
            -size.z * 0.5f + padding.z
        );
    }

    private Vector3 GridInnerMax()
    {
        Vector3 size = config.boxSize;

        Vector3 padding = config.gridPadding;

        return new Vector3(
            size.x * 0.5f - padding.x,
            CeilingSurfaceY() - padding.y,
            size.z * 0.5f - padding.z
        );
    }

    private Vector3 CellToWorld(Vector3Int cell)
    {
        Vector3 min = GridInnerMin();
        Vector3 max = GridInnerMax();

        float x = GetCellCoordinate(
            cell.x,
            config.gridX,
            min.x,
            max.x,
            config.cellSize.x
        );

        float y = GetCellCoordinate(
            cell.y,
            config.gridY,
            min.y,
            max.y,
            config.cellSize.y
        );

        float z = GetCellCoordinate(
            cell.z,
            config.gridZ,
            min.z,
            max.z,
            config.cellSize.z
        );

        Vector3 localPosition =
            new Vector3(x, y, z);

        return stageRoot.TransformPoint(
            localPosition
        );
    }

    private float GetCellCoordinate(
        int index,
        int count,
        float minimum,
        float maximum,
        float cellWidth)
    {
        float halfCell =
            Mathf.Max(0.01f, cellWidth) * 0.5f;

        float start = minimum + halfCell;
        float end = maximum - halfCell;

        if (end < start)
        {
            return (minimum + maximum) * 0.5f;
        }

        if (count <= 1)
        {
            return (start + end) * 0.5f;
        }

        float t =
            index / (float)(count - 1);

        return Mathf.Lerp(start, end, t);
    }

    private bool IsInSafeArea(
        Vector3 worldPosition,
        float radius)
    {
        if (playerSpawn == null)
        {
            return true;
        }

        Vector2 blockXZ = new Vector2(
            worldPosition.x,
            worldPosition.z
        );

        Vector2 spawnXZ = new Vector2(
            playerSpawn.position.x,
            playerSpawn.position.z
        );

        float safeRadius =
            Mathf.Max(
                0f,
                radius + config.extraSpawnSafeRadius
            );

        return Vector2.SqrMagnitude(
            blockXZ - spawnXZ
        ) < safeRadius * safeRadius;
    }

    private bool IsCellInsideStage(Vector3Int cell)
    {
        return cell.x >= 0 &&
               cell.x < config.gridX &&
               cell.y >= 0 &&
               cell.y < config.gridY &&
               cell.z >= 0 &&
               cell.z < config.gridZ;
    }

    private bool TryOccupy(Vector3Int cell)
    {
        if (!IsCellInsideStage(cell))
        {
            return false;
        }

        return occupied.Add(cell);
    }

    private float Next01()
    {
        return (float)rng.NextDouble();
    }

    private void Shuffle(List<Vector3Int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(0, i + 1);

            Vector3Int temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    private List<Vector3Int> CreateAllCells()
    {
        List<Vector3Int> cells =
            new List<Vector3Int>();

        for (int y = 0; y < config.gridY; y++)
        {
            for (int x = 0; x < config.gridX; x++)
            {
                for (int z = 0; z < config.gridZ; z++)
                {
                    cells.Add(
                        new Vector3Int(x, y, z)
                    );
                }
            }
        }

        return cells;
    }

    // ==================================================
    // Blocks
    // ==================================================

    private void PlaceBlocks()
    {
        if (normalBlockPrefab == null &&
            breakableBlockPrefab == null)
        {
            Debug.LogWarning(
                "[StageGenerator] Block prefabs are missing.",
                this
            );

            return;
        }

        List<Vector3Int> candidates =
            CreateAllCells();

        Shuffle(candidates);

        int maxBlocks =
            Mathf.Max(0, config.maxBlockCount);

        int placed = 0;

        foreach (Vector3Int cell in candidates)
        {
            if (placed >= maxBlocks)
            {
                break;
            }

            if (!config.enable3DBlockPlacement &&
                cell.y > 0)
            {
                continue;
            }

            Vector3 worldPosition =
                CellToWorld(cell);

            float fillRate =
                GetBlockFillRate(cell.y);

            if (Next01() > fillRate)
            {
                continue;
            }

            if (IsInSafeArea(
                    worldPosition,
                    difficulty.safeRadius))
            {
                continue;
            }

            if (occupied.Contains(cell))
            {
                continue;
            }

            GameObject selectedPrefab =
                ChooseBlockPrefab();

            if (selectedPrefab == null)
            {
                continue;
            }

            if (!TryOccupy(cell))
            {
                continue;
            }

            Spawn(
                selectedPrefab,
                "Block",
                worldPosition,
                config.cellSize * 0.9f,
                applyBounce: true
            );

            placed++;
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"[StageGenerator] Blocks placed={placed}",
                this
            );
        }
    }

    private float GetBlockFillRate(int y)
    {
        float baseRate =
            difficulty.blockFillRate;

        if (!config.enable3DBlockPlacement)
        {
            return baseRate;
        }

        float normalizedHeight =
            config.gridY <= 1
                ? 0f
                : y / (float)(config.gridY - 1);

        float weight;

        if (normalizedHeight < 0.33f)
        {
            weight = config.lowerLayerWeight;
        }
        else if (normalizedHeight < 0.66f)
        {
            weight = config.middleLayerWeight;
        }
        else
        {
            weight = config.upperLayerWeight;
        }

        return Mathf.Clamp01(
            baseRate * weight
        );
    }

    private GameObject ChooseBlockPrefab()
    {
        bool useBreakable =
            breakableBlockPrefab != null &&
            Next01() < difficulty.breakableBlockRate;

        if (useBreakable)
        {
            return breakableBlockPrefab;
        }

        if (normalBlockPrefab != null)
        {
            return normalBlockPrefab;
        }

        return breakableBlockPrefab;
    }

    // ==================================================
    // Mines
    // ==================================================

    private void PlaceMines()
    {
        if (minePrefab == null)
        {
            return;
        }

        List<Vector3Int> candidates =
            CreateAllCells();

        Shuffle(candidates);

        int count = 0;

        int maxCount =
            Mathf.Max(0, difficulty.mineMaxCount);

        foreach (Vector3Int cell in candidates)
        {
            if (count >= maxCount)
            {
                break;
            }

            if (occupied.Contains(cell))
            {
                continue;
            }

            if (Next01() > difficulty.mineFillRate)
            {
                continue;
            }

            Vector3 worldPosition =
                CellToWorld(cell);

            float safeRadius = Mathf.Max(
                difficulty.safeRadius,
                difficulty.mineMinDistanceFromSpawn
            );

            if (IsInSafeArea(
                    worldPosition,
                    safeRadius))
            {
                continue;
            }

            if (!TryOccupy(cell))
            {
                continue;
            }

            Spawn(
                minePrefab,
                "Mine",
                worldPosition,
                Vector3.one,
                applyBounce: false
            );

            count++;
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"[StageGenerator] Mines placed={count}",
                this
            );
        }
    }

    // ==================================================
    // Rescues
    // ==================================================

    private void PlaceRescues()
    {
        if (rescuePrefab == null)
        {
            return;
        }

        int minimumCount =
            Mathf.Max(0, difficulty.rescueMinCount);

        int maximumCount =
            Mathf.Max(
                minimumCount,
                difficulty.rescueMaxCount
            );

        int targetCount = rng.Next(
            minimumCount,
            maximumCount + 1
        );

        List<Vector3Int> candidates =
            CreateAllCells();

        Shuffle(candidates);

        int placed = 0;

        foreach (Vector3Int cell in candidates)
        {
            if (placed >= targetCount)
            {
                break;
            }

            if (occupied.Contains(cell))
            {
                continue;
            }

            Vector3 worldPosition =
                CellToWorld(cell);

            float safeRadius = Mathf.Max(
                difficulty.safeRadius,
                difficulty.rescueMinDistanceFromSpawn
            );

            if (IsInSafeArea(
                    worldPosition,
                    safeRadius))
            {
                continue;
            }

            if (!TryOccupy(cell))
            {
                continue;
            }

            Spawn(
                rescuePrefab,
                "Rescue",
                worldPosition,
                Vector3.one,
                applyBounce: false
            );

            placed++;
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"[StageGenerator] Rescues placed=" +
                $"{placed}/{targetCount}",
                this
            );
        }
    }

    // ==================================================
    // Spawn
    // ==================================================

    private void Spawn(
        GameObject prefab,
        string fallbackName,
        Vector3 worldPosition,
        Vector3 scale,
        bool applyBounce)
    {
        GameObject go;

        if (prefab != null)
        {
            go = Instantiate(
                prefab,
                worldPosition,
                Quaternion.identity,
                stageRoot
            );

            go.name = prefab.name;
        }
        else
        {
            go = GameObject.CreatePrimitive(
                PrimitiveType.Cube
            );

            go.name = fallbackName;

            go.transform.SetParent(
                stageRoot,
                false
            );

            go.transform.position =
                worldPosition;
        }

        go.transform.localScale = scale;

        if (applyBounce)
        {
            Collider col =
                go.GetComponent<Collider>();

            if (col != null &&
                bounceMaterial != null)
            {
                col.material = bounceMaterial;
            }
        }
    }
}