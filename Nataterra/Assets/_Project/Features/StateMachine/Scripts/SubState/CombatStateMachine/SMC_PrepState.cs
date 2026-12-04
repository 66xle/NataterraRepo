using System.Buffers.Text;
using System.Collections.Generic;
using UnityEngine;

public class SMC_PrepState : GameplayBaseState
{
    Dictionary<string, Group> DictGroupAssigned = new();
    Dictionary<string, Group> DictGroupBench = new();
    int currentMelee;
    int currentRanged;

    public SMC_PrepState(StateMachineManager context, GameplayStateFactory combatStateFactory) : base(context, combatStateFactory)
    {

    }

    public override void EnterState()
    {
        Debug.Log("Entered Prep State");

        currentMelee = 0;
        currentRanged = 0;

        CombatCtx.SwitchState += SwitchState;
        CombatCtx.OnAssignGroup += AssignGroup;
        CombatCtx.OnClientReady += ClientReady;

        SetupGroups();
    }

    public override void UpdateState() { }

    public override void FixedUpdateState() { }
    public override void ExitState() 
    {
        CombatCtx.SwitchState -= SwitchState;
        CombatCtx.OnAssignGroup -= AssignGroup;
        CombatCtx.OnClientReady -= ClientReady;
    }

    public override void CheckSwitchState() { }

    public override void InitializeSubState() { }

    void SwitchState(GameplayState state)
    {
        SwitchState(Factory.Waiting());
    }

    void ClientReady()
    {
        CombatCtx.SendCommandToServer(CreateCommand.ClientReady(DictGroupAssigned));
    }

    void SetupGroups()
    {
        foreach (string guid in CombatCtx.DictGroupPrep.Keys)
        {
            Group group = CombatCtx.DictGroupPrep[guid];

            if (group.IsMelee && currentMelee < CombatCtx.GroupPositioning.MeleeSlots)
            {
                currentMelee++;
                DictGroupAssigned.Add(guid, group);
            } 
            else if (!group.IsMelee && currentRanged < CombatCtx.GroupPositioning.RangedSlots)
            {
                currentRanged++;
                DictGroupAssigned.Add(guid, group);
            }

            DictGroupBench.Add(guid, group);
        }
    }



    void AssignGroup(Group group, string position)
    {
        
    }
}
