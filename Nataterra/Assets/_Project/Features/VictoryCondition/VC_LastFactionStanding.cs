using PurrNet;
using UnityEngine;

public class VC_LastFactionStanding : VictoryCondition
{

    public VC_LastFactionStanding(VictoryConditionData data, ServerMapWrapper map)
    {
        Init(data);

        map.OnPlayerEliminated += LastFactionStanding;
    }

    void LastFactionStanding(PlayerID playerID, ServerMapWrapper map)
    {
        Complete(playerID, map);
    }
}
