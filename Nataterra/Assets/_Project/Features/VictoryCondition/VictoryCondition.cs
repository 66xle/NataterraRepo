using PurrNet;
using System;
using UnityEngine;

public class VictoryCondition
{
    public string Title;
    public string Description;

    public PlayerID? Winner;
    public bool IsCompleted;

    public void Init(VictoryConditionData data)
    {
        Title = data.Title;
        Description = data.Description;

        IsCompleted = false;
        Winner = null;
    }

    protected void Complete(PlayerID winner, ServerMapWrapper map)
    {
        if (IsCompleted)
            return;

        IsCompleted = true;
        Winner = winner;
        map.OnVictoryComplete?.Invoke(this);
    }
}
