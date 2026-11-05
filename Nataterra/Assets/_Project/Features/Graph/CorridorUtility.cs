using System.Collections.Generic;
using UnityEngine;
using Pathfinding;

public static class CorridorUtility
{
    private static readonly Vector2Int[] Directions =
    {
        new( 1,  0), new(-1,  0),
        new( 0,  1), new( 0, -1),
        new( 1,  1), new(-1,  1),
        new( 1, -1), new(-1, -1)
    };

    public static Dictionary<GraphNode, uint> CalculateEdgePenalties(GridGraph graph, HashSet<GraphNode> allowedNodes, int penaltyWidth, uint maxPenalty)
    {
        Dictionary<GraphNode, int> distances = new();
        Dictionary<GraphNode, uint> penalties = new();
        Queue<Vector2Int> queue = new();

        // Identify boundary nodes.
        for (int z = 0; z < graph.depth; z++)
        {
            for (int x = 0; x < graph.width; x++)
            {
                GridNodeBase node = graph.GetNode(x, z);
                if (node == null || !allowedNodes.Contains(node))
                    continue;

                bool isBoundary = false;

                foreach (Vector2Int direction in Directions)
                {
                    int nx = x + direction.x;
                    int nz = z + direction.y;

                    if (nx < 0 || nx >= graph.width || nz < 0 || nz >= graph.depth)
                    {
                        isBoundary = true;
                        break;
                    }

                    GraphNode neighbour = graph.GetNode(nx, nz);
                    if (neighbour == null || !allowedNodes.Contains(neighbour))
                    {
                        isBoundary = true;
                        break;
                    }
                }

                if (isBoundary)
                {
                    distances[node] = 0;
                    queue.Enqueue(new Vector2Int(x, z));
                }
            }
        }

        // Expand inward from the boundary.
        while (queue.Count > 0)
        {
            Vector2Int position = queue.Dequeue();
            GridNodeBase current = graph.GetNode(position.x, position.y);
            int nextDistance = distances[current] + 1;

            if (nextDistance > penaltyWidth)
                continue;

            foreach (Vector2Int direction in Directions)
            {
                int nx = position.x + direction.x;
                int nz = position.y + direction.y;

                if (nx < 0 || nx >= graph.width || nz < 0 || nz >= graph.depth)
                    continue;

                GridNodeBase neighbour = graph.GetNode(nx, nz);

                if (neighbour == null || !allowedNodes.Contains(neighbour) || distances.ContainsKey(neighbour))
                    continue;

                distances[neighbour] = nextDistance;
                queue.Enqueue(new Vector2Int(nx, nz));
            }
        }

        // Convert distances into penalties.
        foreach (var pair in distances)
        {
            if (pair.Value > penaltyWidth)
                continue;

            float falloff = 1f - (float)pair.Value / penaltyWidth;
            penalties[pair.Key] = (uint)(maxPenalty * falloff);
        }

        return penalties;
    }
}