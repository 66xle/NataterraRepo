using PurrNet;
using UnityEngine;

public class VC_BattlefieldDominance : VictoryCondition
{
    public int NeededWins;
    public int CurrentWins;


    public VC_BattlefieldDominance(VictoryConditionData data, ServerMapWrapper map)
    {
        Init(data);

        NeededWins = data.NeededWins;
        CurrentWins = 0;

        map.OnBattleComplete += BattleComplete;
    }

    void BattleComplete(PlayerID winner, ServerMapWrapper map)
    {
        CurrentWins = Mathf.Clamp(CurrentWins + 1, 0, NeededWins);

        if (CurrentWins >= NeededWins)
        {
            Complete(winner, map);
        }
    }
}
