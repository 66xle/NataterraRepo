using Pathfinding;
using UnityEngine;

public static class ReachablePathUtility
{
    public static void Configure(AIPath aiPath)
    {
        if (aiPath == null)
            return;

        aiPath.constrainInsideGraph = true;

        Seeker seeker = aiPath.GetComponent<Seeker>();

        if (seeker == null)
        {
            Debug.LogWarning(
                $"No Seeker found on {aiPath.name}."
            );

            return;
        }

        // Prevent duplicate subscriptions.
        seeker.preProcessPath -= ConfigurePath;
        seeker.preProcessPath += ConfigurePath;
    }

    private static void ConfigurePath(Path path)
    {
        if (path is ABPath abPath)
        {
            abPath.calculatePartial = true;
        }
    }
}
