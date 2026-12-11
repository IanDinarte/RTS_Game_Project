using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

/**
 * apagar esta merda
*/
public class UnitWaypointNavigation : MonoBehaviour
{
    private NavMeshAgent agent;
    private UnitController unitController;

    public List<Transform> initialWaypoints = new List<Transform>();
    // [SerializeField] private float waypointReachThreshold = 0.10f;
    private LinkedList<Vector3> waypoints = new LinkedList<Vector3>();

    [Header("Avoidance")]
    [SerializeField] LayerMask avoidMask;
    [SerializeField] float avoidDistance = 1f;
    [SerializeField] float avoidRadius = 0.3f;
    [SerializeField] private float avoidInterval = 0.2f;
    [SerializeField] private float maxWalkDistance = 1f;
    private Vector2 avoidPoint;
    private float avoidTimer;
    private NavMeshHit navMeshHit;
    readonly RaycastHit2D[] avoidHits = new RaycastHit2D[4];
    private ContactFilter2D avoidFilter;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        unitController = GetComponent<UnitController>();
    }

    private void Start()
    {
    }

    private void Update()
    {
        if (!agent.isOnNavMesh || !agent.isStopped || unitController.currentDestination == (Vector2)transform.position) return;

        // if (currentDestination != unitController.currentDestination)
        // {
        //     currentDestination = unitController.currentDestination;
        // }

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            if (waypoints.Count > 0)
            {
                MoveToNextWaypoint();
            }
            else
            {
                Debug.Log("Continuing main path...");
                unitController.SetDestination(unitController.currentDestination);
            }
        }

        avoidTimer -= Time.deltaTime;
        if (avoidTimer <= 0)
        {
            CalculateAvoidPoint();
        }
    }

    public void SetRoute(IList<Vector3> points)
    {
        if (points.Count > 0)
        {
            foreach (Vector3 point in points)
            {
                waypoints.AddFirst(point);
            }
        }
    }

    /**
     * If the route doesn't exist and you're trying to add a waypoint, it means that it 
     * will be a route with one point. To support detours, the point is duplicated at 
     * the end of the route, that way, anytime the unit detours to another point in the 
     * middle of the route, it will always remember the original route finish point.
     */
    public void AddWaypointStart(Vector3 point)
    {
        if (waypoints.Count == 0)
        {
            SetRoute(new[] { point });
            return;
        }

        waypoints.AddFirst(point);
    }

    public void AddWaypointEnd(Vector3 point)
    {
        if (waypoints.Count == 0)
        {
            SetRoute(new[] { point });
            return;
        }

        waypoints.AddLast(point);
    }

    public void ClearRoute()
    {
        if (waypoints.Count > 0)
        {
            waypoints.Clear();
        }
    }

    public void MoveToNextWaypoint()
    {
        if (waypoints.Count > 0)
        {
            agent.SetDestination(waypoints.First.Value);
            waypoints.RemoveFirst();
        }
    }

    private void CalculateAvoidPoint()
    {
        avoidTimer = avoidInterval;
        avoidPoint = Vector2.zero;

        Vector2 dir = agent.velocity.normalized;
        int count = Physics2D.CircleCast(transform.position, avoidRadius, dir, avoidFilter, avoidHits, avoidDistance);

        for (int i = 0; i < count; i++)
        {
            var col = avoidHits[i].collider;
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

            avoidPoint = Vector2.Dot(perp, toOther) > 0 ? -perp : perp;
            Vector3 side = transform.position + (Vector3)(avoidPoint * 0.3f) + (Vector3)(dir * 0.3f);

            if (NavMesh.SamplePosition(side, out navMeshHit, maxWalkDistance, agent.areaMask) && avoidPoint != Vector2.zero)
            {
                // agent.SetDestination(navMeshHit.position);
                AddWaypointStart(agent.destination);
                AddWaypointStart(navMeshHit.position);
                MoveToNextWaypoint();
            }
            break;
        }
    }

    private void TestAvoid()
    {
        NavMeshPath path = new NavMeshPath();

        NavMesh.CalculatePath(transform.position, unitController.currentDestination, NavMesh.AllAreas, path);

        for (int i = 0; i < path.corners.Length; i++)
        {

        }
    }
}
