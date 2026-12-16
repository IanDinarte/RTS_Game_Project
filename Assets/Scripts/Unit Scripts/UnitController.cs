using System;
using NavMeshPlus.Components;
using UnityEngine;
using UnityEngine.AI;

/**
     * How the units will behave when provoked (i.e attacked or aggroed).
     * AGGRESSIVE: Will follow the target until it's dead.
     * DEFENSIVE: Will follow the target to a certain point then go back.
     * STAND: Won't follow the target but will attack if it's in range.
     * PASSIVE: Won't react at all.
    */
public enum UnitBehaviour
{
    AGGRESSIVE = 0,
    DEFENSIVE = 1,
    STAND = 2,
    PASSIVE = 3
}

public enum UnitType
{
    REGULAR = 0,
    WORKER = 1,
    MAIN = 2
}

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
    private UnitWorkController unitWorkController;

    [SerializeField] private UnitType type;

    public bool isMoving;
    public bool isManualMove;
    private float repathDelay = 0.5f;
    private float nextRepathTime;
    public Vector2 currentDestination;
    private int obstacleToggleVersion;
    private NavMeshPath calcPath;


    [SerializeField] private Vector3 stuckAnchor;
    private float stuckTimer;
    [SerializeField] private float stuckLimit = 0.5f;

    [Header("Debug")]
    [SerializeField] private float debugTimer = 2f;
    private float timer;

    public UnitType Type { get => type; set => type = value; }

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        unitAttackController = GetComponent<UnitAttackController>();
        unitWorkController = GetComponent<UnitWorkController>();
        animator = GetComponentInChildren<Animator>();
        navMeshObstacle = GetComponent<NavMeshObstacle>();
        agent = GetComponent<NavMeshAgent>();

        calcPath = new NavMeshPath();

        if (agent.enabled)
        {
            navMeshObstacle.enabled = false;
        }
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        selectedGameObject = transform.Find("Selected").gameObject;
        SetSelectedVisible(false);
    }

    private void Start()
    {
        if (Type == UnitType.MAIN)
        {
            GameRTSController.Instance.RegisterMainUnit(this);
            // Debug.Log("Main Unit: " + GameRTSController.Instance.MainUnit.gameObject.name);
        }
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            timer = debugTimer;
            // Debug.Log("Path Pending: " + agent.pathPending + "| Has Path: " + agent.hasPath + "| Velocity: " + agent.velocity.sqrMagnitude);
        }

        // if (unitAttackController != null)
        // {
        //     if (unitAttackController.CurrentTarget != null)
        //     {
        //         if (!unitAttackController.inAttackRange)
        //         {
        //             // if (Time.time >= nextRepathTime)
        //             // {
        //             SetDestination(unitAttackController.CurrentTarget.transform.position);
        //             // }
        //         }
        //         else
        //         {
        //             Stop();
        //         }
        //     }
        //     else if (unitAttackController.CurrentTarget == null && !isManualMove && !isMoving)
        //     {
        //         if (Time.time >= lastBehaviourRefreshTime + behaviourDelay)
        //         {
        //             AutoBehave(null);
        //         }
        //     }
        // }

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

        if (agent.hasPath || unitAttackController != null && unitAttackController.CurrentTarget != null && !unitAttackController.InAttackRange)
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
                if (unitAttackController != null)
                {
                    if (unitAttackController.CurrentTarget != null)
                    {
                        unitAttackController.AutoBehave(unitAttackController.CurrentTarget);
                    }
                    else
                    {
                        unitAttackController.AutoBehave(null);
                    }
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

    //passar setattack e resource target pros respetivos controllers
    public void OrderMove(Vector2 pos)
    {
        // currentDestination = pos;
        SetAttackTarget(null);
        SetTargetResource(null);
        isManualMove = true;
        if (unitAttackController != null) unitAttackController.LastBehaviourRefreshTime = Time.time;
        // agent.SetDestination(pos);
        SetDestination(pos);
    }

    public void OrderGather(ResourceController resource)
    {
        if (agent.enabled)
        {
            agent.ResetPath();
        }
        SetAttackTarget(null);
        isManualMove = true;
        SetTargetResource(resource);
    }

    public async void SetDestination(Vector2 pos)
    {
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

        if (unitAttackController != null)
        {
            unitAttackController.LastBehaviourRefreshTime = Time.time;
            // unitAttackController.InterruptAttack();
            SetAttackTarget(null);
        }

        if (unitWorkController != null)
        {
            SetTargetResource(null);
        }
    }

    public void SetAttackTarget(UnitController attackTarget)
    {
        if (agent.enabled)
        {
            agent.ResetPath();
        }

        if (unitAttackController != null)
        {
            unitAttackController.SetAttackTarget(attackTarget);
        }
    }

    public void SetTargetResource(ResourceController resource)
    {
        if (agent.enabled)
        {
            agent.ResetPath();
        }

        if (unitWorkController != null)
        {
            unitWorkController.SetTargetResource(resource);
            unitWorkController.isForcedAction = isManualMove;
        }
    }

    // public void SetAttackTarget(UnitController attackTarget)
    // {
    //     if (agent.enabled)
    //     {
    //         agent.ResetPath();
    //     }

    //     if (unitAttackController != null)
    //     {
    //         if (unitAttackController.isAttacking)
    //         {
    //             unitAttackController.InterruptAttack();
    //         }
    //         unitAttackController.CurrentTarget = attackTarget;

    //         if (attackTarget != null)
    //         {
    //             isManualMove = false;
    //             // SetDestination(attackTarget.transform.position);
    //             unitAttackController.CurrentTargetHitController = attackTarget.GetComponent<UnitHitController>();
    //         }
    //         else
    //         {
    //             unitAttackController.CurrentTargetHitController = null;
    //         }
    //     }
    // }

    private void UpdateFacingDirection()
    {
        if (isMoving)
        {
            if (Mathf.Abs(agent.velocity.x) > 0.01f)
            {
                spriteRenderer.flipX = agent.velocity.x < 0f;
            }
        }
        else if (unitAttackController != null && unitAttackController.CurrentTarget != null && unitAttackController.InAttackRange == true)
        {
            float dirToTargetX = unitAttackController.CurrentTarget.transform.position.x - transform.position.x;
            if (Mathf.Abs(dirToTargetX) > 0.01f)
            {
                spriteRenderer.flipX = dirToTargetX < 0f;
            }
        }
    }

    //passar pro attack controller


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
