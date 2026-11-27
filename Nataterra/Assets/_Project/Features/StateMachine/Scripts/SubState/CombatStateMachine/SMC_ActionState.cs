using UnityEngine;

public class SMC_ActionState : GameplayBaseState
{
    public SMC_ActionState(StateMachineManager context, GameplayStateFactory combatStateFactory) : base(context, combatStateFactory)
    {

    }

    public override void EnterState()
    {
        Debug.Log("Entered Action State");

        CombatCtx.SwitchState += SwitchState;
    }

    public override void UpdateState() { }

    public override void FixedUpdateState() { }
    public override void ExitState()
    {
        CombatCtx.SwitchState -= SwitchState;
    }

    public override void CheckSwitchState() { }

    public override void InitializeSubState() { }

    void SwitchState(GameplayState state)
    {

    }
}
