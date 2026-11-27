using UnityEngine;

public class SMC_PlayState : GameplayBaseState
{
    public SMC_PlayState(StateMachineManager context, GameplayStateFactory combatStateFactory) : base(context, combatStateFactory)
    {

    }

    public override void EnterState()
    {
        Debug.Log("Entered Play State");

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
