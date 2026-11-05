using UnityEngine;

public class SMM_VictoryState : GameplayBaseState
{
    public SMM_VictoryState(StateMachineManager context, GameplayStateFactory combatStateFactory) : base(context, combatStateFactory) { }

    public override void EnterState()
    {
        Debug.Log("Entered Victory State");
    }

    public override void UpdateState()
    {
        Victory();
    }

    public override void FixedUpdateState() { }
    public override void ExitState() { }

    public override void CheckSwitchState() { }

    public override void InitializeSubState() { }

    void Victory()
    {
        // check if game action are completed

        // show victory UI
        Debug.Log("Victory");

        MapCtx.GS.UISystem.ShowVictoryUI(MapCtx.VictoryCondition);
    }
}
