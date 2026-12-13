using UnityEngine;

public class SMC_WaitingState : GameplayBaseState
{
    public SMC_WaitingState(StateMachineManager context, GameplayStateFactory combatStateFactory) : base(context, combatStateFactory)
    {

    }

    public override void EnterState()
    {
        Debug.Log("Entered Waiting State");

        CombatCtx.SwitchState += SwitchState;
        CombatCtx.OnEndRoundReady += EndRound;
    }

    public override void UpdateState() { }

    public override void FixedUpdateState() { }
    public override void ExitState()
    {
        CombatCtx.SwitchState -= SwitchState;
        CombatCtx.OnEndRoundReady -= EndRound;
    }

    public override void CheckSwitchState() { }

    public override void InitializeSubState() { }

    void SwitchState(GameplayState state)
    {
        switch (state)
        {
            case GameplayState.Prep:
                SwitchState(Factory.Prep());
                return;
            case GameplayState.Play:
                SwitchState(Factory.Play());
                return;
            default:
                Debug.LogError("State not found");
                return;
        }
    }

    void EndRound(bool isContinue)
    {
        var command = CreateCommand.EndRound(isContinue);
        CombatCtx.SendCommandToServer(command);
    }
}
