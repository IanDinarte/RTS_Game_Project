using System;
using NavMeshPlus.Components;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(NavMeshObstacle))]
public class UnitController : MonoBehaviour
{
    private GameObject selectedGameObject;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private NavMeshAgent agent;
    private NavMeshObstacle navMeshObstacle;
    private UnitAttackController unitAttackController;

    /**
     * How the units will behave when provoked (i.e attacked or aggroed).
     * AGGRESSIVE: Will follow the target until it's dead.
     * DEFENSIVE: Will follow the target to a certain point then go back.
     * STAND: Won't follow the target but will attack if it's in range.
     * PASSIVE: Won't react at all.
    */
    public enum UnitBehaviour
    {
        AGGRESSIVE,
        DEFENSIVE,
        STAND,
        PASSIVE
    }
    [SerializeField] private UnitBehaviour currentBehaviour = UnitBehaviour.AGGRESSIVE;
    public UnitBehaviour CurrentBehaviour { get => currentBehaviour; set => currentBehaviour = value; }

    [SerializeField] private float aggroRange;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private ContactFilter2D enemyFilter;
    public bool isMoving;
    public bool isManualMove;
    private float repathDelay = 0.5f;
    private float nextRepathTime;
    public Vector2 currentDestination;
    private int obstacleToggleVersion;
    private NavMeshPath calcPath;

    [Header("Behaviour")]
    [SerializeField] private float behaviourDelay = 1f;
    [SerializeField] private float lastBehaviourRefreshTime;
    private readonly Collider2D[] hitBuffer = new Collider2D[8];

    [SerializeField] private Vector3 stuckAnchor;
    private float stuckTimer;
    [SerializeField] private float stuckLimit = 0.5f;

    [Header("Debug")]
    [SerializeField] private float debugTimer = 2f;
    private float timer;

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        unitAttackController = GetComponent<UnitAttackController>();
        animator = GetComponentInChildren<Animator>();
        navMeshObstacle = GetComponent<NavMeshObstacle>();
        agent = GetComponent<NavMeshAgent>();

        calcPath = new NavMeshPath();

        enemyFilter = new ContactFilter2D();
        enemyFilter.SetLayerMask(enemyLayer);
        // enemyFilter.SetLayerMask(LayerMask.GetMask(gameObject.CompareTag("Enemy") ? "AllyUnit" : "HostileUnit"));
        enemyFilter.useTriggers = true;

        if (agent.enabled)
        {
            navMeshObstacle.enabled = false;
        }
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        selectedGameObject = transform.Find("Selected").gameObject;
        SetSelectedVisible(false);
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            timer = debugTimer;
            // Debug.Log("Path Pending: " + agent.pathPending + "| Has Path: " + agent.hasPath + "| Velocity: " + agent.velocity.sqrMagnitude);
        }

        if (unitAttackController != null)
        {
            if (unitAttackController.CurrentTarget != null)
            {
                if (!unitAttackController.inAttackRange)
                {
                    // if (Time.time >= nextRepathTime)
                    // {
                    SetDestination(unitAttackController.CurrentTarget.transform.position);
                    // }
                }
                else
                {
                    Stop();
                }
            }
            else if (unitAttackController.CurrentTarget == null && !isManualMove && !isMoving)
            {
                if (Time.time >= lastBehaviourRefreshTime + behaviourDelay)
                {
                    AutoBehave(null);
                }
            }
        }

        if (!agent.isOnNavMesh) return;

        if (isMoving && !agent.pathPending && !agent.hasPath && agent.velocity.sqrMagnitude <= 0.01f)
        {
            Stop();
        }

        isMoving = agent.hasPath || agent.velocity.sqrMagnitude > 0.01f;
        animator.SetBool("IsMoving", isMoving);

        // if (!agent.pathPending && !agent.hasPath && agent.remainingDistance <= agent.stoppingDistance)
        // {
        //     // Debug.Log("stopped");
        //     // agent.ResetPath();
        //     // isManualMove = false;
        //     // ToggleObstacle(true);
        //     Stop();
        // }

        if (agent.hasPath || unitAttackController.CurrentTarget != null && !unitAttackController.inAttackRange)
        {
            if ((transform.position - stuckAnchor).sqrMagnitude > agent.radius * agent.radius * 0.25f)
            {
                stuckAnchor = transform.position;
                stuckTimer = 0f;
            }
            else if ((stuckTimer += Time.deltaTime) > stuckLimit)
            {
                stuckTimer = 0f;
                Stop();
                nextRepathTime = Time.time + repathDelay;
                if (unitAttackController != null && unitAttackController.CurrentTarget != null)
                {
                    AutoBehave(unitAttackController.CurrentTarget);
                }
                else
                {
                    AutoBehave(null);
                }
            }
        }
        else
        {
            stuckAnchor = transform.position;
            stuckTimer = 0f;
        }

        UpdateFacingDirection();
    }

    /**
    *   Toggle "selected" visual effect under unit.
    */
    public void SetSelectedVisible(bool visible)
    {
        selectedGameObject.SetActive(visible);
    }

    public void OrderMove(Vector2 pos)
    {
        // currentDestination = pos;
        SetAttackTarget(null);
        isManualMove = true;
        lastBehaviourRefreshTime = Time.time;
        if (unitAttackController != null)
        {
            unitAttackController.InterruptAttack();
        }
        // agent.SetDestination(pos);
        SetDestination(pos);
    }

    public async void SetDestination(Vector2 pos)
    {
        // if (NavMesh.CalculatePath(transform.position, pos, agent.areaMask, calcPath)
        // && calcPath.status == NavMeshPathStatus.PathPartial && calcPath.corners.Length > 0)
        // {
        //     nextRepathTime = Time.time + repathDelay;
        //     pos = calcPath.corners[calcPath.corners.Length - 1];
        // }

        await ToggleObstacle(false);
        agent.SetDestination(pos);
    }

    public async void Stop()
    {
        if (agent.enabled)
        {
            agent.ResetPath();
        }
        isMoving = false;
        animator.SetBool("IsMoving", false);
        isManualMove = false;
        await ToggleObstacle(true);
    }

    /**
     * attack and other future actions
     * */
    public void InterruptAction()
    {
        if (agent.enabled)
        {
            agent.ResetPath();
        }
        lastBehaviourRefreshTime = Time.time;
        if (unitAttackController != null)
        {
            unitAttackController.InterruptAttack();
        }
        SetAttackTarget(null);
    }

    public void SetAttackTarget(UnitController attackTarget)
    {
        unitAttackController.InterruptAttack();
        unitAttackController.CurrentTarget = attackTarget;

        if (attackTarget != null)
        {
            isManualMove = false;
            // SetDestination(attackTarget.transform.position);
            unitAttackController.CurrentTargetHitController = attackTarget.GetComponent<UnitHitController>();
        }
        else
        {
            unitAttackController.CurrentTargetHitController = null;
        }
    }

    private void UpdateFacingDirection()
    {
        if (isMoving)
        {
            if (Mathf.Abs(agent.velocity.x) > 0.01f)
            {
                spriteRenderer.flipX = agent.velocity.x < 0f;
            }
        }
        else if (unitAttackController != null && unitAttackController.CurrentTarget != null && unitAttackController.inAttackRange == true)
        {
            float dirToTargetX = unitAttackController.CurrentTarget.transform.position.x - transform.position.x;
            if (Mathf.Abs(dirToTargetX) > 0.01f)
            {
                spriteRenderer.flipX = dirToTargetX < 0f;
            }
        }
    }

    private void AutoBehave(UnitController unitToIgnore)
    {
        UnitController ignoreUnit = unitToIgnore;
        lastBehaviourRefreshTime = Time.time;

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
        Debug.Log($"{name}: count={count}/{hitBuffer.Length}");

        for (int i = 0; i < count; i++)
        {
            // bool isEnemy = gameObject.CompareTag("Enemy")
            // ? hitBuffer[i].CompareTag("Ally") || hitBuffer[i].CompareTag("Player")
            // : hitBuffer[i].CompareTag("Enemy");

            // if (!isEnemy) continue;

            UnitController newEnemyController = hitBuffer[i].GetComponent<UnitController>();
            if (newEnemyController == null || newEnemyController == ignoreUnit) continue;

            float newDistance = ((Vector2)hitBuffer[i].transform.position - (Vector2)transform.position).sqrMagnitude;
            if (newDistance < distance)
            {
                distance = newDistance;
                enemyController = newEnemyController;
            }

            // return enemyController;
        }
        Debug.Log(enemyController);
        return enemyController;
    }

    public async Awaitable ToggleObstacle(bool toggle)
    {
        int version = ++obstacleToggleVersion;

        if (toggle)
        {
            agent.enabled = false;
            navMeshObstacle.enabled = true;
            // Debug.Log("Enabling obstacle.");
            return;
        }

        navMeshObstacle.enabled = false;

        float timeout = Time.time + 0.5f;
        while (!NavMesh.SamplePosition(transform.position, out _, 0.15f, NavMesh.AllAreas))
        {
            if (Time.time > timeout) return;

            await Awaitable.NextFrameAsync();

            if (this == null || version != obstacleToggleVersion) return;
        }

        // Debug.Log("Enabling agent.");
        agent.enabled = true;
    }
}
