using Alchemy.Inspector;
using DrawXXL;
using Pathfinding;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(Seeker))]
public class AIPathTraversalSetup : MonoBehaviour
{
    [Header("Corridor")]
    [SerializeField] int CorridorTag = 3;
    [SerializeField] int PenaltyWidth = 4;
    [SerializeField] uint MaxPenalty = 1000;

    [Header("Debug")]
    [SerializeField] private bool ShowDebug = true;
    [SerializeField] private bool ShowOutsideNodes;
    [SerializeField] private float NodeSize = 0.3f;

    private Seeker _seeker;
    private CorridorTraversal _provider;

    private HashSet<GraphNode> _allowedNodes;
    private Dictionary<GraphNode, uint> _edgePenalties;

    private void Awake()
    {
        Initialize();

        _seeker = GetComponent<Seeker>();
        _seeker.preProcessPath += OnPreProcessPath;
    }

    private void OnDestroy()
    {
        if (_seeker != null)
            _seeker.preProcessPath -= OnPreProcessPath;
    }

    private void OnPreProcessPath(Path path)
    {
        if (_provider != null)
            path.traversalProvider = _provider;
    }

    [Button]
    public void Initialize()
    {
        GridGraph graph = AstarPath.active.data.gridGraph;
        _allowedNodes = new();

        for (int z = 0; z < graph.depth; z++)
        {
            for (int x = 0; x < graph.width; x++)
            {
                GridNodeBase node = graph.GetNode(x, z);

                if (node != null && node.Tag == CorridorTag)
                    _allowedNodes.Add(node);
            }
        }

        _edgePenalties = CorridorUtility.CalculateEdgePenalties(graph, _allowedNodes, PenaltyWidth, MaxPenalty);
        _provider = new CorridorTraversal(_allowedNodes, _edgePenalties);

        Debug.Log($"Corridor initialized: {_allowedNodes.Count} nodes, {_edgePenalties.Count} penalized nodes.");
    }

    private void OnDrawGizmos()
    {
        DrawBasics.usedUnityLineDrawingMethod = DrawBasics.UsedUnityLineDrawingMethod.gizmoLines;

        if (!ShowDebug || AstarPath.active == null || _edgePenalties == null || _allowedNodes == null)
            return;

        GridGraph graph = AstarPath.active.data.gridGraph;

        if (graph == null)
            return;

        for (int z = 0; z < graph.depth; z++)
        {
            for (int x = 0; x < graph.width; x++)
            {
                GridNodeBase node = graph.GetNode(x, z);

                if (node == null)
                    continue;

                Color color = Color.white;

                bool allowed = _allowedNodes != null && _allowedNodes.Contains(node); 
                if (!allowed)
                {
                    if (!ShowOutsideNodes) continue;

                    color = Color.black;
                }
                else if (_edgePenalties != null && _edgePenalties.TryGetValue(node, out uint penalty))
                {
                    float intensity = MaxPenalty > 0 ? (float)penalty / MaxPenalty : 0f;

                    color = Color.Lerp(Color.green, Color.red, intensity);
                }

                if (color == Color.white)
                    continue;
                

                Vector3 position = (Vector3)node.position;
                DrawShapes.Square(position, NodeSize, color, Quaternion.identity * Vector3.up);
                
            }
        }
    }
}