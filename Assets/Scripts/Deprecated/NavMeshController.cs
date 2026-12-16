using NavMeshPlus.Components;
using UnityEngine;
using UnityEngine.AI;

public class NavMeshController : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    public static NavMeshController Instance { get; private set; }

    [SerializeField] public NavMeshSurface surface2D;
    [SerializeField] private float minUpdateInterval = 0.25f;

    // [Header("Agent Settings")]
    // [SerializeField] private float AvoidancePredictionTime = 2;
    // [SerializeField] private int PathfindingIterationsPerFrame = 100;

    private bool dirty;
    private float nextAllowedUpdate;
    private AsyncOperation currentOperation;

    void Awake()
    {
        Instance = this;
        if (surface2D == null) surface2D = GetComponent<NavMeshSurface>();
        // NavMesh.avoidancePredictionTime = AvoidancePredictionTime;
        // NavMesh.pathfindingIterationsPerFrame = PathfindingIterationsPerFrame;
    }

    // public void MarkDirty() => dirty = true;

    void Update()
    {
        // if (!dirty) return;
        // if (Time.time < nextAllowedUpdate) return;
        // if (currentOperation != null && !currentOperation.isDone) return;

        // dirty = false;
        // nextAllowedUpdate = Time.time + minUpdateInterval;
        // currentOperation = surface2D.UpdateNavMesh(surface2D.navMeshData);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
