using Alchemy.Inspector;
using DrawXXL;
using Pathfinding;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public class AITraversal : MonoBehaviour
{
    [Header("Corridor")]
    [SerializeField] private GraphUpdateScene CorridorScene;
    [SerializeField] bool EnableCorridor = true;
    [SerializeField] int PenaltyWidth = 4;
    [SerializeField] uint MaxPenalty = 1000;

    [Header("Debug")]
    [SerializeField] private bool ShowDebug = true;
    [SerializeField] private bool ShowOutsideNodes;
    [SerializeField] private float NodeSize = 0.3f;
    [SerializeField] private int MaxNodes = 100;

    [Header("AI")]
    [SerializeField] Transform Formation;

    private List<Seeker> _seekers;

    private CorridorTraversal _provider;

    private HashSet<GraphNode> _allowedNodes;
    private Dictionary<GraphNode, uint> _edgePenalties;

    private readonly List<(GraphNode node, Color color)> _debugNodes = new();

    private void Awake()
    {
        if (!EnableCorridor)
            return;

        _seekers = Formation.GetComponentsInChildren<Seeker>().ToList();

        List<Vector3> worldPoints = new();
        foreach (Vector3 point in CorridorScene.points)
        {
            Vector3 worldPoint = CorridorScene.transform.InverseTransformPoint(point);
            worldPoints.Add(worldPoint);
        }

        Initialize(_seekers, worldPoints);
    }

    public void Initialize(List<Seeker> seekers, List<Vector3> points)
    {
        GridGraph graph = AstarPath.active.data.gridGraph; 
        _allowedNodes = _allowedNodes = CorridorUtility.GetAllowedNodes(graph, points);

        _edgePenalties = CorridorUtility.CalculateEdgePenalties(graph, _allowedNodes, PenaltyWidth, MaxPenalty);
        _provider = new CorridorTraversal(_allowedNodes, _edgePenalties);

        Debug.Log($"Corridor initialized: {_allowedNodes.Count} nodes, {_edgePenalties.Count} penalized nodes.");

        foreach (Seeker seeker in seekers)
        {
            CorridorPositionConstraint constraint = seeker.GetComponent<CorridorPositionConstraint>();
            constraint.Initialize(_provider);
        }
    }


    private void OnDrawGizmos()
    {
        DrawBasics.usedUnityLineDrawingMethod = DrawBasics.UsedUnityLineDrawingMethod.gizmoLines;

        if (!ShowDebug || AstarPath.active == null || _edgePenalties == null || _allowedNodes == null || MaxNodes <= 0)
            return;

        GridGraph graph = AstarPath.active.data.gridGraph;

        if (graph == null || _edgePenalties.Count == 0)
            return;

        _debugNodes.Clear();

        // Collect only nodes that should actually be drawn.
        foreach (var entry in _edgePenalties)
        {
            GraphNode node = entry.Key;
            uint penalty = entry.Value;

            bool allowed = _allowedNodes.Contains(node);

            Color color;

            if (!allowed)
            {
                if (!ShowOutsideNodes)
                    continue;

                color = Color.black;
            }
            else
            {
                float intensity = MaxPenalty > 0
                    ? (float)penalty / MaxPenalty
                    : 0f;

                color = Color.Lerp(Color.green, Color.red, intensity);
            }

            if (color == Color.white)
                continue;

            _debugNodes.Add((node, color));
        }

        int totalNodes = _debugNodes.Count;

        if (totalNodes == 0)
            return;

        // Draw every node if under the limit.
        if (totalNodes <= MaxNodes)
        {
            for (int i = 0; i < totalNodes; i++)
                DrawDebugNode(_debugNodes[i]);

            return;
        }

        // Evenly distribute MaxNodes across all drawable nodes.
        float step = (float)(totalNodes - 1) / (MaxNodes - 1);

        for (int i = 0; i < MaxNodes; i++)
        {
            int index = Mathf.RoundToInt(i * step);
            DrawDebugNode(_debugNodes[index]);
        }
    }

    private void DrawDebugNode((GraphNode node, Color color) entry)
    {
        Vector3 position = (Vector3)entry.node.position;
        DrawShapes.Square(position, NodeSize, entry.color, Quaternion.identity * Vector3.up);
    }
}