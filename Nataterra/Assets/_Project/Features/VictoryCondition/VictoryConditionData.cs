using Alchemy.Inspector;
using UnityEngine;

[CreateAssetMenu(fileName = "Victory Condition", menuName = "Victory Condition")]
public class VictoryConditionData : ScriptableObject
{
    public string Title = "Insert Title";
    public string Description = "Insert Description";
    public VictoryConditionType Type;

    [ShowIf("BattlefieldDominance")] public int NeededWins;


    bool BattlefieldDominance()
    {
        if (Type == VictoryConditionType.BattlefieldDominance)
            return true;

        return false;
    }
}
