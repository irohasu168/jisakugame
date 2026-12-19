using UnityEngine;

public class BossStageController : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private DungeonManager dungeonManager;

    [SerializeField]
    private MidBossController bossController;

    [Header("Boss Objects")]
    [SerializeField]
    private GameObject bossRoot;

    [SerializeField]
    private GameObject bossVisualRoot;

    [Header("Spawn")]
    [SerializeField]
    private Transform bossSpawnPoint;

    [SerializeField]
    private Vector3 fallbackBossSpawnPosition =
        new Vector3(0f, -3f, 5f);

    private Renderer[] bossRenderers;
    private Collider[] bossColliders;

    private bool bossStageActive;

    private void Awake()
    {
        if (dungeonManager == null)
        {
            dungeonManager =
                FindObjectOfType<DungeonManager>();
        }

        if (bossController == null)
        {
            bossController =
                GetComponentInChildren<MidBossController>(true);
        }

        if (bossRoot == null && bossController != null)
        {
            bossRoot = bossController.gameObject;
        }

        if (bossRoot != null)
        {
            bossRenderers =
                bossRoot.GetComponentsInChildren<Renderer>(true);

            bossColliders =
                bossRoot.GetComponentsInChildren<Collider>(true);
        }

        SetBossStageActive(false);
    }

    public void RefreshVisibility()
    {
        if (dungeonManager == null)
        {
            return;
        }

        bool shouldBeActive =
            dungeonManager.IsCurrentBossStage;

        if (!shouldBeActive)
        {
            SetBossStageActive(false);
            return;
        }

        SetBossStageActive(false);

        MoveBossToSpawnPosition();

        if (bossController != null)
        {
            bossController.ResetBoss();
        }

        SetBossStageActive(true);
    }

    private void MoveBossToSpawnPosition()
    {
        if (bossRoot == null)
        {
            return;
        }

        Vector3 position =
            bossSpawnPoint != null
                ? bossSpawnPoint.position
                : fallbackBossSpawnPosition;

        bossRoot.transform.position = position;
    }

    private void SetBossStageActive(bool active)
    {
        bossStageActive = active;

        if (bossController != null)
        {
            bossController.enabled = true;
            bossController.SetBossStageActive(active);
        }

        if (bossVisualRoot != null)
        {
            bossVisualRoot.SetActive(active);
        }

        if (bossRenderers != null)
        {
            foreach (Renderer renderer in bossRenderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = active;
                }
            }
        }

        if (bossColliders != null)
        {
            foreach (Collider collider in bossColliders)
            {
                if (collider != null)
                {
                    collider.enabled = active;
                }
            }
        }
    }
}