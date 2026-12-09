using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(LineRenderer), typeof(NavMeshAgent))]
public class PathDrawer : MonoBehaviour
{
    public LineRenderer line;
    public Transform target;
    public NavMeshAgent agent;

    [Header("Configurações 2D")]
    [Tooltip("Mantém a linha visível acima do chão no eixo Z")]
    public float lineZOffset = -0.1f;

    private void Awake()
    {
        if (line == null) line = GetComponent<LineRenderer>();
        if (agent == null) agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        if (target != null)
        {
            SetDestinationAndDraw(target.position);
        }
    }

    private void Update()
    {
        // Atualiza a linha em tempo real enquanto o agente se move pelo caminho
        if (agent != null && agent.isOnNavMesh && agent.hasPath)
        {
            DrawPath(agent.path);
        }
        else if (line.positionCount > 0)
        {
            // Limpa a linha quando o agente chega ao destino
            line.positionCount = 0;
        }
    }

    public async void SetDestinationAndDraw(Vector3 destination)
    {
        if (agent == null || !agent.isOnNavMesh) return;

        agent.SetDestination(destination);

        // Espera o NavMesh terminar de calcular a rota (com await!)
        while (agent.pathPending)
        {
            await Awaitable.NextFrameAsync();
            if (this == null) return; // Evita erro se o objeto for destruído durante a espera
        }

        DrawPath(agent.path);
    }

    private void DrawPath(NavMeshPath path)
    {
        if (path == null || path.corners.Length < 2)
        {
            line.positionCount = 0;
            return;
        }

        // 1. Define o tamanho do array ANTES de atribuir as posições
        line.positionCount = path.corners.Length;

        // 2. Começa o loop em 0 para incluir a posição inicial do agente
        for (int i = 0; i < path.corners.Length; i++)
        {
            Vector3 point = path.corners[i];
            point.z = lineZOffset; // Garante que a linha fique na frente do mapa 2D
            line.SetPosition(i, point);
        }
    }
}