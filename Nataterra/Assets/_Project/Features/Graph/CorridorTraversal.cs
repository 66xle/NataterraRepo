using System.Collections.Generic;
using Pathfinding;

public class CorridorTraversal : ITraversalProvider
{
    private readonly HashSet<GraphNode> _allowedNodes;
    private readonly Dictionary<GraphNode, uint> _edgePenalties;

    public CorridorTraversal(HashSet<GraphNode> allowedNodes, Dictionary<GraphNode, uint> edgePenalties)
    {
        _allowedNodes = allowedNodes;
        _edgePenalties = edgePenalties;
    }

    public bool CanTraverse(Path path, GraphNode node)
    {
        return node.Walkable && _allowedNodes.Contains(node) && (path.enabledTags >> (int)node.Tag & 1) != 0;
    }

    public uint GetTraversalCost(Path path, GraphNode node)
    {
        uint baseCost = DefaultITraversalProvider.GetTraversalCost(path, node);

        if (_edgePenalties == null || !_edgePenalties.TryGetValue(node, out uint penalty))
            return baseCost;

        ulong totalCost = (ulong)baseCost + penalty;
        return totalCost > uint.MaxValue ? uint.MaxValue : (uint)totalCost;
    }
}