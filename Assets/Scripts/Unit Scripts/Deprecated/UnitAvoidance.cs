using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/**
 * Apagar esta merda
*/
public class UnitAvoidance : MonoBehaviour
{
    [SerializeField] NavMeshAgent agent;
    [SerializeField] UnitController unitController;

    [SerializeField] LayerMask unitMask;

    [SerializeField] float checkInterval = 0.2f;

    [SerializeField] float lookAhead = 1f;

    [SerializeField] float radius = 0.3f;

    [SerializeField] float sideSpeed = 1f;
    // [SerializeField] float sideSpeedMultiplier = 0.4f;

    private ContactFilter2D filter;
    readonly RaycastHit2D[] hits = new RaycastHit2D[4];
    public Vector2 sideDir;
    private NavMeshHit navMeshHit;
    [SerializeField] private float maxDistance = 1f;
    [SerializeField] private float reachThreshold = 0.25f;
    float timer;

    void Awake()
    {
        unitController = GetComponent<UnitController>();
        agent = GetComponent<NavMeshAgent>();
        filter = new ContactFilter2D();
        filter.SetLayerMask(unitMask);
        filter.useTriggers = true;
    }

    void Start()
    {
        sideSpeed = agent.speed;
    }

    void Update()
    {
        if (!agent.isOnNavMesh) return;

        if (HasArrived() && sideDir == Vector2.zero)
        {
            Debug.Log("voltando");
            agent.SetDestination(unitController.currentDestination);
        }

        if (agent.isStopped || agent.velocity.sqrMagnitude < 0.01f)
        {
            sideDir = Vector2.zero;
            return;
        }

        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            timer = checkInterval;
            sideDir = Vector2.zero;

            Vector2 dir = agent.velocity.normalized;
            int count = Physics2D.CircleCast(transform.position, radius, dir, filter, hits, lookAhead);

            for (int i = 0; i < count; i++)
            {
                var col = hits[i].collider;
                // if (col.gameObject == gameObject) continue;
                if (col.gameObject.transform.IsChildOf(transform)) continue;
                if (gameObject.CompareTag("Enemy"))
                {
                    if (col.gameObject.CompareTag("Player") || col.gameObject.CompareTag("Ally")) continue;
                }
                else
                {
                    if (col.gameObject.CompareTag("Enemy")) continue;
                }

                Vector2 toOther = (Vector2)col.transform.position - (Vector2)transform.position;
                Vector2 perp = new Vector2(-dir.y, dir.x);

                sideDir = Vector2.Dot(perp, toOther) > 0 ? -perp : perp;
                Vector3 side = transform.position + (Vector3)(sideDir * 0.3f) + (Vector3)(dir * 0.3f);

                if (NavMesh.SamplePosition(side, out navMeshHit, maxDistance, agent.areaMask) && sideDir != Vector2.zero)
                {
                    agent.SetDestination(navMeshHit.position);
                }
                break;
            }
        }
    }

    private void CalculateSideDetour()
    {
        timer = checkInterval;
        sideDir = Vector2.zero;

        Vector2 dir = agent.velocity.normalized;
        int count = Physics2D.CircleCast(transform.position, radius, dir, filter, hits, lookAhead);

        for (int i = 0; i < count; i++)
        {
            var col = hits[i].collider;
            // if (col.gameObject == gameObject) continue;
            if (col.gameObject.transform.IsChildOf(transform)) continue;
            if (gameObject.CompareTag("Enemy"))
            {
                if (col.gameObject.CompareTag("Player") || col.gameObject.CompareTag("Ally")) continue;
            }
            else
            {
                if (col.gameObject.CompareTag("Enemy")) continue;
            }

            Vector2 toOther = (Vector2)col.transform.position - (Vector2)transform.position;
            Vector2 perp = new Vector2(-dir.y, dir.x);

            sideDir = Vector2.Dot(perp, toOther) > 0 ? -perp : perp;
            Vector3 side = transform.position + (Vector3)(sideDir * 0.3f) + (Vector3)(dir * 0.3f);

            if (NavMesh.SamplePosition(side, out navMeshHit, maxDistance, agent.areaMask) && sideDir != Vector2.zero)
            {
                agent.SetDestination(navMeshHit.position);
            }
            break;
        }
    }

    private bool HasArrived()
    {
        float distance = Vector2.Distance(transform.position, navMeshHit.position);

        float tolerance = Mathf.Max(agent.stoppingDistance, reachThreshold);

        return distance <= tolerance;
    }

    // void Update()
    // {
    //     if (agent.isStopped || agent.velocity.sqrMagnitude < 0.01f)
    //     {
    //         sideDir = Vector2.zero;
    //         return;
    //     }

    //     // Debug.Log(agent.velocity);
    //     timer -= Time.deltaTime;
    //     if (timer <= 0)
    //     {
    //         timer = checkInterval;
    //         sideDir = Vector2.zero;

    //         Vector2 dir = agent.velocity.normalized;
    //         int count = Physics2D.CircleCast(transform.position, radius, dir, filter, hits, lookAhead);

    //         for (int i = 0; i < count; i++)
    //         {
    //             var col = hits[i].collider;
    //             // if (col.gameObject == gameObject) continue;
    //             if(col.gameObject.transform.IsChildOf(transform)) continue;
    //             if (gameObject.CompareTag("Enemy"))
    //             {
    //                 if (col.gameObject.CompareTag("Player") || col.gameObject.CompareTag("Ally")) continue;
    //             }
    //             else
    //             {
    //                 if (col.gameObject.CompareTag("Enemy")) continue;
    //             }

    //             Vector2 toOther = (Vector2)col.transform.position - (Vector2)transform.position;
    //             Vector2 perp = new Vector2(-dir.y, dir.x);

    //             sideDir = Vector2.Dot(perp, toOther) > 0 ? -perp : perp;
    //             break;
    //         }
    //     }

    //     if (sideDir != Vector2.zero)
    //     {
    //         Vector3 step = (Vector3)(sideDir * (sideSpeed * sideSpeedMultiplier) * Time.deltaTime);
    //         // if (!NavMesh.Raycast(transform.position, transform.position + step, out _, agent.areaMask))
    //         // {
    //         agent.Move(step);
    //         // }
    //     }
    // }
}
