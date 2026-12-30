using PurrNet;
using System.Buffers.Text;
using System.Collections.Generic;
using UnityEngine;

public class SMC_PrepState : GameplayBaseState
{
    List<string> listMelee = new();
    List<string> listRanged = new();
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
        GetPlayerGroupData(out List<GroupData> groupData);
        CombatCtx.GS.UISystem.ShowGroupIcons(groupData);
    }

    public override void UpdateState() { }

    public override void FixedUpdateState() { }
    public override void ExitState() 
    {
        CombatCtx.SwitchState -= SwitchState;
        CombatCtx.OnAssignGroup -= AssignGroup;
        CombatCtx.OnClientReady -= ClientReady;

        CombatCtx.GS.UISystem.DisableGroupIcons();
    }

    public override void CheckSwitchState() { }

    public override void InitializeSubState() { }

    void SwitchState(GameplayState state)
    {
        SwitchState(Factory.Waiting());
    }

    void ClientReady()
    {
        CombatCtx.SendCommandToServer(CreateCommand.ClientReady(listMelee, listRanged));
    }

    void SetupGroups()
    {
        foreach (string guid in CombatCtx.DictGroupPrep.Keys)
        {
            Group group = CombatCtx.DictGroupPrep[guid];

            if (group.IsMelee && listMelee.Count < CombatCtx.GroupPositioning.MeleeSlots)
            {
                listMelee.Add(guid);
            } 
            else if (!group.IsMelee && listRanged.Count < CombatCtx.GroupPositioning.RangedSlots)
            {
                listRanged.Add(guid);
            }

            DictGroupBench.Add(guid, group);
        }
    }



    void AssignGroup(Group group, string position)
    {
        
    }

    public void GetPlayerGroupData(out List<GroupData> groupData)
    {
        DetermineMeleeRangedGroups(CombatCtx.localPlayer.Value, out List<UnitGroup> melee, out List<UnitGroup> ranged);

        groupData = CreateGroupData(CombatCtx.localPlayer.Value, melee, ranged);
    }

    void DetermineMeleeRangedGroups(PlayerID playerID, out List<UnitGroup> melee, out List<UnitGroup> ranged)
    {
        melee = new();
        ranged = new();

        foreach (string guid in CombatCtx.DictGroupPrep.Keys)
        {
            UnitGroup group = CombatCtx.GetUnitGroup(guid);
            if (group.IsMelee)
            {
                melee.Add(group);
                continue;
            }

            ranged.Add(group);
        }
    }

    List<GroupData> CreateGroupData(PlayerID playerID, List<UnitGroup> melee, List<UnitGroup> ranged)
    {
        GroupPositioning groupPositioning = CombatCtx.GroupPositioning;

        List<Vector3> meleePositons = groupPositioning.GenerateRow(melee.Count, false);
        List<Vector3> rangedPositions = groupPositioning.GenerateRow(ranged.Count, true);

        List<GroupData> groupData = new List<GroupData>();
        for (int i = 0; i < melee.Count; i++)
        {
            groupData.Add(new(playerID, melee[i].GUID, melee[i].UnitCount, melee[i].GroupType, meleePositons[i], true));
        }

        for (int i = 0; i < ranged.Count; i++)
        {
            groupData.Add(new(playerID, ranged[i].GUID, ranged[i].UnitCount, ranged[i].GroupType, rangedPositions[i], false));
        }

        return groupData;
    }
}
