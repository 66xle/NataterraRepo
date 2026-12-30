using PurrNet;
using System;
using System.Collections.Generic;
using TGS;

public class GameplaySystem : NetworkBehaviour
{
    public MapStateMachine MSM;
    public CombatStateMachine CSM;

    public UnitSystem UnitSystem { get; private set; }
    public UISystem UISystem { get; private set; }
    public PathSystem PathSystem { get; private set; }
    public CombatSystem CombatSystem { get; private set; }

    public TerrainGridSystem TGS { get; private set; }


    private Queue<Action> _eventQueue = new();

    
    private void Awake()
    {
        UnitSystem = GetComponentInChildren<UnitSystem>();
        UISystem = GetComponentInChildren<UISystem>();
        PathSystem = GetComponentInChildren<PathSystem>();
        CombatSystem = GetComponentInChildren<CombatSystem>();
    }

    public void Setup()
    {
        TGS = TerrainGridSystem.instance;
    }

    public void AddEventQueue(Action action)
    {
        _eventQueue.Enqueue(action);

        if (_eventQueue.Count == 1)
        {
            _eventQueue.Peek()?.Invoke();
        }
    }

    public void RemoveEventQueue()
    {
        _eventQueue.Dequeue();

        if (_eventQueue.Count > 0)
        {
            _eventQueue.Peek()?.Invoke();
        }
    }

    [ObserversRpc]
    public void PlayerVictoryToAll(VictoryCondition victory)
    {
        MSM.VictoryCondition = victory;
    }

    [ObserversRpc]
    public void SetStateChanges(List<StateChange> changes)
    {
        foreach (StateChange state in changes)
        {
            MSM.SetCellState(state.State, state.CellIndex);
        }
    }

    [TargetRpc]
    public void SetClientFactionState(PlayerID playerID, FactionState state)
    {
        MSM.SetFactionState(state);
    }

    [ObserversRpc]
    public void SetFaction(Dictionary<PlayerID, Base> dictFactions)
    {
        MSM.SetFaction(dictFactions);
    }


    [ObserversRpc]
    public void SetUnitGroupChangesToAll(List<UnitGroupChange> changes)
    {
        foreach (UnitGroupChange state in changes)
        {
            CSM.SetUnitGroup(state.GUID, state.Group);
        }
    }
}
