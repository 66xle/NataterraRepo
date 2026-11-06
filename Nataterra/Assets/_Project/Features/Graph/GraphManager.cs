using UnityEngine;
using Pathfinding;
using Alchemy.Inspector;
using System.Collections;


public class GraphManager : MonoBehaviour
{
    private void Start()
    {
        ApplyEdgePenalties();
    }

    [Header("Edge Penalties")]
    public int Penalty = 5000;
    [Min(1)] public int EdgePenaltyWidth = 5;

    [Button]
    public void ApplyEdgePenalties()
    {
        AstarPath astar = AstarPath.active;
        if (astar == null)
        {
            Debug.LogError("No active AstarPath found.");
            return;
        }

        GridGraph gg = astar.data.gridGraph;
        if (gg == null)
        {
            Debug.LogError("No Grid Graph found.");
            return;
        }

        int penaltyWidth = Mathf.Max(1, EdgePenaltyWidth);
        int maxPenalty = Mathf.Max(0, Penalty);

        // Cache original walkability before processing.
        bool[,] walkable = new bool[gg.width, gg.depth];

        for (int z = 0; z < gg.depth; z++)
        {
            for (int x = 0; x < gg.width; x++)
            {
                GridNodeBase node = gg.GetNode(x, z);
                int connectionCount = 0;

                node.GetConnections(_ => connectionCount++);

                if (connectionCount == 0)
                {
                    node.Walkable = false;
                    continue;
                }

                walkable[x, z] = gg.GetNode(x, z).Walkable;
            }
        }

        astar.AddWorkItem(new AstarWorkItem(ctx =>
        {
            for (int z = 0; z < gg.depth; z++)
            {
                for (int x = 0; x < gg.width; x++)
                {
                    var node = gg.GetNode(x, z);

                    if (!walkable[x, z])
                        continue;

                    int distanceToEdge = penaltyWidth + 1;

                    // Search neighbouring nodes for non-walkable edges.
                    for (int dz = -penaltyWidth; dz <= penaltyWidth; dz++)
                    {
                        for (int dx = -penaltyWidth; dx <= penaltyWidth; dx++)
                        {
                            int nx = x + dx;
                            int nz = z + dz;

                            // Outside graph bounds counts as an edge.
                            if (nx < 0 || nx >= gg.width || nz < 0 || nz >= gg.depth)
                            {
                                distanceToEdge = Mathf.Min(distanceToEdge, Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)));

                                continue;
                            }

                            if (!walkable[nx, nz])
                            {
                                int distance = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz));

                                distanceToEdge = Mathf.Min(distanceToEdge, distance);
                            }
                        }
                    }

                    if (distanceToEdge > penaltyWidth)
                        continue;

                    float multiplier = 1f - (distanceToEdge - 1f) / penaltyWidth;

                    uint penalty = (uint)Mathf.RoundToInt(maxPenalty * multiplier);

                    ulong total = (ulong)node.Penalty + penalty;

                    node.Penalty = (uint)Mathf.Min(total, uint.MaxValue);
                }
            }
        }));

        astar.FlushWorkItems();

        Debug.Log("Grid edge penalties applied.");
    }


}
