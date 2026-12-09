using UnityEngine;
using UnityEngine.AI;

/**
 * bug: da pra matar outro inimigo por bluetooth mudando de alvo no meio da animação de ataque.
*/
[RequireComponent(typeof(NavMeshAgent))]
public class UnitAttackController : MonoBehaviour
{
    private NavMeshAgent agent;
    private Animator animator;
    private UnitController myUnitController;

    [SerializeField]
    private UnitController currentTarget;

    [SerializeField]
    private UnitHitController currentTargetHitController;

    public UnitController CurrentTarget
    {
        get => currentTarget;
        set => currentTarget = value;
    }
    public UnitHitController CurrentTargetHitController
    {
        get => currentTargetHitController;
        set => currentTargetHitController = value;
    }

    [SerializeField]
    public int attackDamage;

    [SerializeField]
    public float attackRange;
    public bool inAttackRange;

    [SerializeField]
    public float attackCooldown;
    private float lastAttackTime;
    private bool isAttacking;

    void Awake()
    {
        myUnitController = GetComponent<UnitController>();
        animator = GetComponentInChildren<Animator>();
        agent = GetComponent<NavMeshAgent>();
        isAttacking = false;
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
                if (Vector2.Distance(this.transform.position, CurrentTarget.transform.position) <= attackRange)
                {
                    if (!inAttackRange)
                    {
                        StartAttack();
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
                }
            }
        }
        else
        {
            if (isAttacking)
            {
                InterruptAttack();
            }
        }
    }

    private async void StartAttack()
    {
        inAttackRange = true;
        // agent.ResetPath();
        agent.avoidancePriority = 0;
        // if (agent.enabled)
        // {
        //     agent.isStopped = true;
        // }
        // myUnitController.Stop();
    }

    private async void StopAttack()
    {
        inAttackRange = false;
        agent.avoidancePriority = 50;
        await myUnitController.ToggleObstacle(false);
        // agent.isStopped = false;
    }

    private void Attack()
    {
        isAttacking = true;
        int variant = Random.Range(1, 3);
        animator.SetInteger("Attack", variant);
    }

    private void InterruptAttack()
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
}
