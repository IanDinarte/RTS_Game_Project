using NavMeshPlus.Components;
using UnityEngine;

public class NavMeshController : MonoBehaviour
{
    public static NavMeshController Instance { get; private set; }

    [SerializeField] public NavMeshSurface surface2D;
    [SerializeField] private float minUpdateInterval = 0.25f;

    private bool dirty;
    private float nextAllowedUpdate;
    private AsyncOperation currentOperation;

    void Awake()
    {
        Instance = this;
        if (surface2D == null) surface2D = GetComponent<NavMeshSurface>();
    }

    public void MarkDirty() => dirty = true;

    void Update()
    {
        if (!dirty) return;
        if (Time.time < nextAllowedUpdate) return;
        if (currentOperation != null && !currentOperation.isDone) return;

        dirty = false;
        nextAllowedUpdate = Time.time + minUpdateInterval;
        currentOperation = surface2D.UpdateNavMesh(surface2D.navMeshData);
    }
}
