using UnityEngine;

public class BossStageGimmickController : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private DungeonManager dungeonManager;

    [Header("Gimmick Roots")]
    [SerializeField]
    private GameObject normalGimmickRoot;

    [SerializeField]
    private GameObject hardGimmickRoot;

    private void Awake()
    {
        if (dungeonManager == null)
        {
            dungeonManager =
                FindObjectOfType<DungeonManager>();
        }

        SetGimmicks(false, false);
    }

    public void RefreshGimmicks()
    {
        if (dungeonManager == null)
        {
            SetGimmicks(false, false);
            return;
        }

        if (!dungeonManager.IsCurrentBossStage)
        {
            SetGimmicks(false, false);
            return;
        }

        DungeonDifficulty difficulty =
            dungeonManager.CurrentDungeonDifficulty;

        bool enableNormal =
            difficulty == DungeonDifficulty.Normal ||
            difficulty == DungeonDifficulty.Hard;

        bool enableHard =
            difficulty == DungeonDifficulty.Hard;

        SetGimmicks(enableNormal, enableHard);
    }

    private void SetGimmicks(
        bool enableNormal,
        bool enableHard)
    {
        if (normalGimmickRoot != null)
        {
            normalGimmickRoot.SetActive(enableNormal);
        }

        if (hardGimmickRoot != null)
        {
            hardGimmickRoot.SetActive(enableHard);
        }
    }
}