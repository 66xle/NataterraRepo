
using PurrNet;
using System.Collections.Generic;

public enum GameplayState
{
    Map,
    WaitingForTurn,
    MovementPhase,
    ResourcePhase,
    CombatPhase,
    DevelopmentPhase,
    VictoryState,

    Combat,
    Prep,
    Waiting,
    Play,
    Action
}


public class GameplayStateFactory
{
    StateMachineManager _content;
    Dictionary<GameplayState, GameplayBaseState> _states = new Dictionary<GameplayState, GameplayBaseState>();

    public GameplayStateFactory(StateMachineManager currentContext)
    {
        _content = currentContext;
        _states[GameplayState.Map] = new SMM_MapState(_content, this);
        _states[GameplayState.WaitingForTurn] = new SMM_WaitingForTurn(_content, this);
        _states[GameplayState.MovementPhase] = new SMM_MovementPhaseState(_content, this);
        _states[GameplayState.ResourcePhase] = new SMM_ResourcePhaseState(_content, this);
        _states[GameplayState.CombatPhase] = new SMM_CombatPhaseState(_content, this);
        _states[GameplayState.DevelopmentPhase] = new SMM_DevelopmentPhaseState(_content, this);
        _states[GameplayState.VictoryState] = new SMM_VictoryState(_content, this);

        _states[GameplayState.Combat] = new SMC_CombatState(_content, this);
        _states[GameplayState.Prep] = new SMC_PrepState(_content, this);
        _states[GameplayState.Waiting] = new SMC_WaitingState(_content, this);
        _states[GameplayState.Play] = new SMC_PlayState(_content, this);
        _states[GameplayState.Action] = new SMC_ActionState(_content, this);
    }

    #region Map

    public GameplayBaseState Map()
    {
        return _states[GameplayState.Map];
    }

    public GameplayBaseState WaitingForTurn()
    {
        return _states[GameplayState.WaitingForTurn];
    }

    public GameplayBaseState MovementPhase()
    {
        return _states[GameplayState.MovementPhase];
    }

    public GameplayBaseState ResourcePhase()
    {
        return _states[GameplayState.ResourcePhase];
    }

    public GameplayBaseState CombatPhase()
    {
        return _states[GameplayState.CombatPhase];
    }

    public GameplayBaseState DevelopmentPhase()
    {
        return _states[GameplayState.DevelopmentPhase];
    }

    public GameplayBaseState VictoryState()
    {
        return _states[GameplayState.VictoryState];
    }

    #endregion

    #region Combat

    public GameplayBaseState Combat()
    {
        return _states[GameplayState.Combat];
    }

    public GameplayBaseState Prep()
    {
        return _states[GameplayState.Prep];
    }

    public GameplayBaseState Waiting()
    {
        return _states[GameplayState.Waiting];
    }

    public GameplayBaseState Play()
    {
        return _states[GameplayState.Play];
    }

    public GameplayBaseState Action()
    {
        return _states[GameplayState.Action];
    }

    #endregion
}
