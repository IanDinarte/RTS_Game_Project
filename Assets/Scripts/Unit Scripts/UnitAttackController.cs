using UnityEngine;
using UnityEngine.AI;

/**
*/
public class UnitAttackController : MonoBehaviour
{
    private Animator animator;
    private UnitController unitController;
    private UnitController currentTarget;
    private UnitHitController currentTargetHitController;
    public UnitController CurrentTarget { get => currentTarget; set => currentTarget = value; }
    public UnitHitController CurrentTargetHitController { get => currentTargetHitController; set => currentTargetHitController = value; }

    [Header("Behaviour")]
    [SerializeField] private UnitBehaviour currentBehaviour = UnitBehaviour.AGGRESSIVE;
    [SerializeField] private float aggroRange;
    [SerializeField] private float behaviourDelay = 1f;
    private float lastBehaviourRefreshTime;
    [SerializeField] private LayerMask enemyLayer;
    private ContactFilter2D enemyFilter;
    private readonly Collider2D[] hitBuffer = new Collider2D[4];

    public UnitBehaviour CurrentBehaviour { get => currentBehaviour; set => currentBehaviour = value; }
    public float LastBehaviourRefreshTime { get => lastBehaviourRefreshTime; set => lastBehaviourRefreshTime = value; }

    [Header("Attack Stats")]
    [SerializeField] private int attackDamage;
    [SerializeField] private float attackRange;
    [SerializeField] private bool inAttackRange;
    [SerializeField] private float attackCooldown;
    private float lastAttackTime;
    private bool isAttacking;

    public bool InAttackRange { get => inAttackRange; set => inAttackRange = value; }

    void Awake()
    {
        unitController = GetComponent<UnitController>();
        animator = GetComponentInChildren<Animator>();
        isAttacking = false;

        enemyFilter = new ContactFilter2D();
        enemyFilter.SetLayerMask(enemyLayer);
        enemyFilter.useTriggers = true;
    }

    void Update()
    {
        if (CurrentTarget != null)
        {
            if (CurrentTargetHitController == null)
            {
                CurrentTargetHitController = CurrentTarget.GetComponent<UnitHitController>();
            }

            if (CurrentTarget.gameObject.CompareTag("Dead"))
            {
                CurrentTarget = null;
                currentTargetHitController = null;
                // agent.ResetPath();
                StopAttack();
            }
            else
            {
                if (Vector2.Distance(CurrentTarget.transform.position, transform.position) <= attackRange)
                {
                    if (!InAttackRange)
                    {
                        InAttackRange = true;
                        unitController.Stop();
                    }

                    if (Time.time >= lastAttackTime + attackCooldown && isAttacking == false)
                    {
                        // Debug.Log("im supposed to attack now.");
                        Attack();
                    }
                }
                else
                {
                    StopAttack();
                    if (!isAttacking)//boneco desiste do alvo se ele sair do aggro range enquanto esta parado.
                    {
                        unitController.SetDestination(CurrentTarget.transform.position);
                    }
                }
            }
        }
        else
        {
            if (isAttacking)
            {
                unitController.Stop();
                InterruptAttack();
            }

            if (!unitController.isManualMove && !unitController.isMoving)
            {
                if (Time.time >= LastBehaviourRefreshTime + behaviourDelay)
                {
                    AutoBehave(null);
                }
            }
        }
    }

    public void SetAttackTarget(UnitController attackTarget)
    {
        if (isAttacking)
        {
            InterruptAttack();
        }
        currentTarget = attackTarget;

        if (attackTarget != null)
        {
            unitController.isManualMove = false;
            currentTargetHitController = attackTarget.GetComponent<UnitHitController>();
        }
        else
        {
            currentTargetHitController = null;
        }
    }

    private async void StopAttack()
    {
        InAttackRange = false;
        await unitController.ToggleObstacle(false);
    }

    private void Attack()
    {
        isAttacking = true;
        int variant = Random.Range(1, 3);
        animator.SetInteger("Attack", variant);
    }

    public void InterruptAttack()
    {
        isAttacking = false;
        animator.SetInteger("Attack", 0);
        animator.Play("Idle");
    }

    public void DealDamage()
    {
        if (currentTargetHitController != null)
        {
            CurrentTargetHitController.TakeDamage(attackDamage);
        }
    }

    public void OnAttackEnd()
    {
        animator.SetInteger("Attack", 0);
        isAttacking = false;
        lastAttackTime = Time.time;
    }

    public void AutoBehave(UnitController unitToIgnore)
    {
        UnitController ignoreUnit = unitToIgnore;
        LastBehaviourRefreshTime = Time.time;

        // Debug.Log("auto behaving");
        switch (currentBehaviour)
        {
            case UnitBehaviour.AGGRESSIVE:
                SetAttackTarget(GetEnemyInRange(ignoreUnit));
                break;
            case UnitBehaviour.DEFENSIVE:
                break;
            case UnitBehaviour.STAND:
                break;
            case UnitBehaviour.PASSIVE:
                break;
            default:
                break;
        }
    }

    private UnitController GetEnemyInRange(UnitController ignoreUnit)
    {
        int count = Physics2D.OverlapCircle(transform.position, aggroRange, enemyFilter, hitBuffer);
        UnitController enemyController = null;
        float distance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            UnitController newEnemyController = hitBuffer[i].GetComponent<UnitController>();
            if (newEnemyController == null || newEnemyController == ignoreUnit) continue;

            float newDistance = ((Vector2)hitBuffer[i].transform.position - (Vector2)transform.position).sqrMagnitude;
            if (newDistance < distance)
            {
                distance = newDistance;
                enemyController = newEnemyController;
            }
        }
        // Debug.Log(enemyController);
        return enemyController;
    }
}
