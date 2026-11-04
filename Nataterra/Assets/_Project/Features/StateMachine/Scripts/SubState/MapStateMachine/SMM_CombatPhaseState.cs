using System.Collections.Generic;
using System.Linq;
using PurrNet;
using UnityEngine;

public class SMM_CombatPhaseState : GameplayBaseState
{
    List<int> listOfCombatNeedToBeResolved = new();

    public SMM_CombatPhaseState(StateMachineManager context, GameplayStateFactory combatStateFactory) : base(context, combatStateFactory) { }
    public override void EnterState()
    {
        Debug.Log("Entered Combat Phase");

        listOfCombatNeedToBeResolved.Clear();

        MapCtx.OnRequestEndPhase += RequestEndPhase;
        MapCtx.OnEndPhase += SwitchToDevelopmentPhase;

        MapCtx.OnSelectCell += SelectBattleCell;
        MapCtx.OnBattleComplete += BattleComplete;

        CheckForCombatState();
    }

    public override void UpdateState() { }

    public override void FixedUpdateState() { }
    public override void ExitState() 
    {
        MapCtx.OnRequestEndPhase -= RequestEndPhase;
        MapCtx.OnEndPhase -= SwitchToDevelopmentPhase;

        MapCtx.OnSelectCell -= SelectBattleCell;
        MapCtx.OnBattleComplete -= BattleComplete;
    }

    public override void CheckSwitchState() { }

    public override void InitializeSubState() { }

    private void SwitchToDevelopmentPhase()
    {
        SwitchState(Factory.DevelopmentPhase());
    }

    void RequestEndPhase()
    {
        MapCtx.SendCommandToServer(CreateCommand.EndPhase());
    }

    void SelectBattleCell()
    {
        int cellIndex = MapCtx.SelectedCell.index;
        List<HexCellState> state = MapCtx.GetState();

        if (!state[cellIndex].IsInCombat)
            return;

        PlayerID player1 = state[cellIndex].DictOfGroups.Keys.ToList()[0];
        PlayerID player2 = state[cellIndex].DictOfGroups.Keys.ToList()[1];

        Base faction1 = MapCtx.GetFaction(player1);
        Base faction2 = MapCtx.GetFaction(player2);

        MapCtx.GS.UISystem.ShowCombatInfo(faction1, faction2, cellIndex);
    }

    void CheckForCombatState()
    {
        List<HexCellState> state = MapCtx.GetState();

        for (int i = 0; i < state.Count; i++)
        {
            if (state[i].IsInCombat)
            {
                listOfCombatNeedToBeResolved.Add(i);
            }
        }

        if (listOfCombatNeedToBeResolved.Count > 0)
            MapCtx.GS.UISystem.EnableEndPhaseButton(false);
        else
            MapCtx.GS.UISystem.EnableEndPhaseButton(true);
    }

    void BattleComplete(int cellIndex)
    {
        listOfCombatNeedToBeResolved.Remove(cellIndex);

        if (listOfCombatNeedToBeResolved.Count == 0)
            MapCtx.GS.UISystem.EnableEndPhaseButton(true);
    }
}
