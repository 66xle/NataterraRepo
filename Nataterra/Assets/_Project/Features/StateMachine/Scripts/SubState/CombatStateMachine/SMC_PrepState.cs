using System.Collections.Generic;
using UnityEngine;

public class SMC_PrepState : GameplayBaseState
{
    public SMC_PrepState(StateMachineManager context, GameplayStateFactory combatStateFactory) : base(context, combatStateFactory)
    {

    }

    public override void EnterState()
    {
        Debug.Log("Entered Prep State");

        CombatCtx.SwitchState += SwitchState;
        CombatCtx.OnAssignGroup += AssignGroup;
    }

    public override void UpdateState() { }

    public override void FixedUpdateState() { }
    public override void ExitState() 
    {
        CombatCtx.SwitchState -= SwitchState;
        CombatCtx.OnAssignGroup -= AssignGroup;
    }

    public override void CheckSwitchState() { }

    public override void InitializeSubState() { }

    void SwitchState(GameplayState state)
    {
        SwitchState(Factory.Waiting());
    }

    void AssignGroup(Group group, string position)
    {
        
    }
}
