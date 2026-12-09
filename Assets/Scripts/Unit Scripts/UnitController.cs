using System;
using NavMeshPlus.Components;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(NavMeshObstacle))]
/**
 * 
*/
public class UnitController : MonoBehaviour
{
    private GameObject selectedGameObject;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private NavMeshAgent agent; //change to private
    // private NavMeshModifierVolume navMeshVolume;
    private NavMeshObstacle navMeshObstacle;
    // public UnitHitController unitHitController; //get e set
    public UnitAttackController unitAttackController;
    public UnitWaypointNavigation wpnav;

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
    public bool isMoving;
    public bool isManualMove;
    private float repathDelay;
    private float nextRepathTime;

    public Vector2 currentDestination;
    private int obstacleToggleVersion;
    private NavMeshPath calcPath;

    [Header("Behaviour")]
    [SerializeField] private float behaviourDelay = 2f;
    [SerializeField] private float lastBehaviourRefreshTime;
    private readonly Collider2D[] hitBuffer = new Collider2D[32];

    //debug
    private float debugTimer = 1f;
    private float timer;

    private void Awake()
    {
        calcPath = new NavMeshPath();
        // currentDestination = transform.position;

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        unitAttackController = GetComponent<UnitAttackController>();
        animator = GetComponentInChildren<Animator>();

        // navMeshVolume = GetComponent<NavMeshModifierVolume>();
        // navMeshVolume.enabled = false;

        navMeshObstacle = GetComponent<NavMeshObstacle>();
        navMeshObstacle.enabled = false;

        wpnav = GetComponent<UnitWaypointNavigation>();

        agent = GetComponent<NavMeshAgent>();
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
            if (!agent.pathPending) Debug.Log(agent.pathStatus);
        }
        if (unitAttackController != null)
        {
            if (unitAttackController.CurrentTarget != null)
            {
                if (!unitAttackController.inAttackRange)
                {
                    if (Time.time >= nextRepathTime)
                    {
                        SetDestination(unitAttackController.CurrentTarget.transform.position);
                    }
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
                    AutoBehave();
                }
            }
        }

        if (!agent.isOnNavMesh) return;

        isMoving = agent.hasPath || agent.velocity.sqrMagnitude > 0.01f;
        animator.SetBool("IsMoving", isMoving);

        if (!agent.pathPending && !agent.hasPath && agent.remainingDistance <= agent.stoppingDistance)
        {
            // Debug.Log("stopped");
            // agent.ResetPath();
            // isManualMove = false;
            // ToggleObstacle(true);
            Stop();
        }

        // Debug.DrawLine(transform.position, agent.destination, Color.red);
        UpdateFacingDirection();
    }

    // public bool HasArrived()
    // {
    //     float distance = Vector2.Distance(transform.position, currentDestination);

    //     float tolerance = Mathf.Max(agent.stoppingDistance, reachThreshold);

    //     return distance <= tolerance;
    // }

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
        // agent.SetDestination(pos);
        SetDestination(pos);
    }

    public async void SetDestination(Vector2 pos)
    {
        if (NavMesh.CalculatePath(transform.position, pos, agent.areaMask, calcPath)
        && calcPath.status == NavMeshPathStatus.PathPartial && calcPath.corners.Length > 0)
        {
            nextRepathTime = Time.time + repathDelay;
            pos = calcPath.corners[calcPath.corners.Length - 1];
        }

        // Debug.Log("moving");
        // animator.SetBool("IsMoving",true);
        await ToggleObstacle(false);
        // currentDestination = pos;
        agent.SetDestination(pos);
    }

    public async void Stop()
    {
        // Debug.Log("i stopped");
        if (agent.enabled)
        {
            agent.ResetPath();
        }
        isMoving = false;
        animator.SetBool("IsMoving", false);
        isManualMove = false;
        lastBehaviourRefreshTime = Time.time;
        await ToggleObstacle(true);
    }

    /**
     * attack and other future actions
     * */
    public void InterruptAction()
    {
        // currentDestination = transform.position;
        if (agent.enabled)
        {
            agent.ResetPath();
        }
        // ToggleObstacle(true);
        lastBehaviourRefreshTime = Time.time;
        SetAttackTarget(null);
    }

    public void SetAttackTarget(UnitController attackTarget)
    {
        unitAttackController.CurrentTarget = attackTarget;

        if (attackTarget != null)
        {
            isManualMove = false;
            SetDestination(attackTarget.transform.position);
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

    private void AutoBehave()
    {
        switch (currentBehaviour)
        {
            case UnitBehaviour.AGGRESSIVE:
                SetAttackTarget(GetEnemyInRange());
                break;
            case UnitBehaviour.DEFENSIVE:
                break;
            case UnitBehaviour.STAND:
                break;
            default: //Behaviour.PASSIVE
                break;
        }
    }

    private UnitController GetEnemyInRange()
    {
        int count = Physics2D.OverlapCircle(transform.position, aggroRange, ContactFilter2D.noFilter, hitBuffer);

        for (int i = 0; i < count; i++)
        {
            if (gameObject.CompareTag("Enemy"))
            {
                if (hitBuffer[i].CompareTag("Ally") || hitBuffer[i].CompareTag("Player"))
                {
                    return hitBuffer[i].GetComponent<UnitController>();
                }
            }
            else
            {
                if (hitBuffer[i].CompareTag("Enemy"))
                {
                    return hitBuffer[i].GetComponent<UnitController>();
                }
            }
        }

        return null;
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
