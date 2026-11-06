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

    [Header("AI")]
    [SerializeField] Transform Formation;

    private List<Seeker> _seekers;

    private CorridorTraversal _provider;

    private HashSet<GraphNode> _allowedNodes;
    private Dictionary<GraphNode, uint> _edgePenalties;

    private void Awake()
    {
        if (!EnableCorridor)
            return;

        _seekers = Formation.GetComponentsInChildren<Seeker>().ToList();

        Initialize();

        foreach (Seeker seeker in _seekers)
        {
            seeker.preProcessPath += OnPreProcessPath;

            CorridorPositionConstraint constraint = seeker.GetComponent<CorridorPositionConstraint>();
            constraint.Initialize(_provider);
        }
    }

    private void OnDestroy()
    {
        foreach (Seeker seeker in _seekers)
        {
            seeker.preProcessPath -= OnPreProcessPath;
        }
    }

    private void OnPreProcessPath(Path path)
    {
        if (_provider != null)
            path.traversalProvider = _provider;
    }


    public void Initialize()
    {
        GridGraph graph = AstarPath.active.data.gridGraph; 
        _allowedNodes = _allowedNodes = CorridorUtility.GetAllowedNodes(graph, CorridorScene);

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