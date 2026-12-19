using System;
using UnityEngine;

public class MidBossController : MonoBehaviour, IDamageable
{
    [Header("Boss HP")]
    [SerializeField, Min(1)]
    private int maxHp = 200;

    [SerializeField]
    private int hp = 200;

    [Header("Shield")]
    [SerializeField, Range(0f, 1f)]
    private float shieldDamageRate = 0.35f;

    [Header("Weak Point")]
    [SerializeField]
    private Transform weakPoint;

    [SerializeField, Min(1)]
    private int weakHitToExpose = 3;

    [SerializeField, Min(1)]
    private int turnsToExpose = 2;

    [SerializeField, Min(1f)]
    private float weakMultiplier = 3f;

    [Header("References")]
    [SerializeField]
    private TurnController turnController;

    [SerializeField]
    private WeakPointVisual weakPointVisual;

    [SerializeField]
    private WeaknessCinematic cinematic;

    private bool weakExposed;
    private bool defeated;
    private bool bossStageActive;

    private int weakHitCount;
    private int turnCount;

    public event Action OnBossDefeated;

    public bool IsAlive => !defeated && hp > 0;
    public bool IsDefeated => defeated;

    public int CurrentHP => hp;
    public int MaxHP => maxHp;

    public bool IsWeakExposed => weakExposed;

    private void Awake()
    {
        maxHp = Mathf.Max(1, maxHp);
        hp = Mathf.Clamp(hp, 0, maxHp);

        if (turnController == null)
        {
            turnController =
                FindObjectOfType<TurnController>();
        }

        if (weakPointVisual == null)
        {
            weakPointVisual =
                GetComponentInChildren<WeakPointVisual>(true);
        }

        bossStageActive = false;
        weakExposed = false;
        defeated = false;

        weakHitCount = 0;
        turnCount = 0;

        UpdateWeakPointVisual();
    }

    private void OnEnable()
    {
        if (turnController == null)
        {
            turnController =
                FindObjectOfType<TurnController>();
        }

        if (turnController != null)
        {
            turnController.OnTurnEnded -= OnTurnEnded;
            turnController.OnTurnEnded += OnTurnEnded;
        }
    }

    private void OnDisable()
    {
        if (turnController != null)
        {
            turnController.OnTurnEnded -= OnTurnEnded;
        }
    }

    public void SetBossStageActive(bool active)
    {
        bossStageActive = active;
    }

    private void OnTurnEnded()
    {
        if (!bossStageActive || defeated)
        {
            return;
        }

        if (weakExposed)
        {
            return;
        }

        turnCount++;

        if (turnCount >= turnsToExpose)
        {
            ExposeWeakness();
        }
    }

    public void RegisterWeakHit()
    {
        if (!bossStageActive)
        {
            return;
        }

        if (defeated || weakExposed)
        {
            return;
        }

        weakHitCount++;

        if (weakHitCount >= weakHitToExpose)
        {
            ExposeWeakness();
        }
    }

    private void ExposeWeakness()
    {
        if (!bossStageActive)
        {
            return;
        }

        if (defeated || weakExposed)
        {
            return;
        }

        weakExposed = true;

        UpdateWeakPointVisual();

        if (cinematic != null)
        {
            Vector3 weakWorldPos =
                weakPoint != null
                    ? weakPoint.position
                    : transform.position;

            cinematic.Play(weakWorldPos);
        }

        Debug.Log(
            "[Boss] Weakness Exposed",
            this
        );
    }

    private void UpdateWeakPointVisual()
    {
        if (weakPointVisual != null)
        {
            weakPointVisual.SetExposed(weakExposed);
        }
    }

    public void ApplyDamage(DamageInfo info)
    {
        if (!bossStageActive || defeated)
        {
            return;
        }

        float multiplier =
            weakExposed
                ? weakMultiplier
                : shieldDamageRate;

        int damage = Mathf.Max(
            0,
            Mathf.RoundToInt(info.Amount * multiplier)
        );

        if (damage <= 0)
        {
            return;
        }

        hp = Mathf.Max(0, hp - damage);

        Debug.Log(
            $"[Boss] Damage={damage}, HP={hp}/{maxHp}",
            this
        );

        if (hp <= 0)
        {
            DefeatBoss();
        }
    }

    private void DefeatBoss()
    {
        if (defeated)
        {
            return;
        }

        defeated = true;

        Debug.Log(
            "[Boss] Defeated",
            this
        );

        OnBossDefeated?.Invoke();
    }

    public void ResetBoss()
    {
        hp = maxHp;

        weakExposed = false;
        defeated = false;

        weakHitCount = 0;
        turnCount = 0;

        UpdateWeakPointVisual();

        Debug.Log(
            $"[Boss] Reset HP={hp}/{maxHp}",
            this
        );
    }
}