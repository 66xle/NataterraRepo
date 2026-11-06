using System.Collections.Generic;
using Pathfinding;
using UnityEngine;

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

    public bool IsNodeAllowed(GraphNode node, int enabledTags)
    {
        return node != null &&
               node.Walkable &&
               _allowedNodes.Contains(node) &&
               (enabledTags >> (int)node.Tag & 1) != 0;
    }

    public bool TryGetClosestAllowedNode(Vector3 position, int enabledTags, float maxDistance, out GraphNode closestNode)
    {
        closestNode = null;

        float closestDistanceSqr = maxDistance * maxDistance;

        foreach (GraphNode node in _allowedNodes)
        {
            if (!IsNodeAllowed(node, enabledTags))
                continue;

            Vector3 nodePosition = (Vector3)node.position;
            float distanceSqr = (nodePosition - position).sqrMagnitude;

            if (distanceSqr > closestDistanceSqr)
                continue;

            closestDistanceSqr = distanceSqr;
            closestNode = node;
        }

        return closestNode != null;
    }
}