using PurrNet;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Rendering.DebugUI;

public struct GroupData
{
    public PlayerID PlayerID;
    public string GUID;
    public int UnitAmount;
    public UnitType UnitType;
    public Vector3 Position;
    public bool IsMeleeRow;

    public GroupData(PlayerID playerID, string guid, int unitAmount, UnitType unitType, Vector3 position, bool isMeleeRow)
    {
        PlayerID = playerID;
        GUID = guid;
        UnitAmount = unitAmount;
        UnitType = unitType;
        Position = position;
        IsMeleeRow = isMeleeRow;
    }
}


public class AH_CombatHandler : IActionHandler<AC_ClientReadyCommand>, IActionHandler<AC_AttackGroupCommand>, IActionHandler<AC_SupportGroupCommand>, IActionHandler<AC_EndRoundCommand>
{
    GameplaySystem _gs;
    ServerCombatWrapper _combat;

    public AH_CombatHandler(GameplaySystem gs, ServerCombatWrapper combat)
    {
        _gs = gs;
        _combat = combat;
    }

    public void Handle(AC_ClientReadyCommand command)
    {
        _combat.SetPlayerReady(command.PlayerID, command.ListMelee, command.ListRanged);
        _gs.CSM.SwitchPlayerState(command.PlayerID, GameplayState.Waiting);

        if (_combat.IsAllPlayersReady())
        {
            _combat.GetPlayerGroups(out List<UnitGroup> groupA, out List<UnitGroup> groupB);
            _combat.GetPlayerGroupData(out List<GroupData> groupDataA, out List<GroupData> groupDataB);

            // spawn units on client
            _gs.CombatSystem.SpawnUnitsToAll(groupDataA, groupDataB);


            List<UnitGroup> sortedInitiative = SortGroupInitiative(groupA, groupB);
            _gs.UISystem.ShowInitiativeUIToAll(sortedInitiative);


            Base factionA = GetGroupFaction(groupA);
            Base factionB = GetGroupFaction(groupB);

            BiomeData biomeData = _combat.DrawBiomeData();
            int bonusInitiativeA = _combat.GetBiomeModifier(biomeData, factionA);
            int bonusInitiativeB = _combat.GetBiomeModifier(biomeData, factionB);

            SetBonusInitiative(groupA, bonusInitiativeA);
            SetBonusInitiative(groupB, bonusInitiativeB);

            List<UnitGroup> sortedBonusInitiative = SortGroupInitiative(groupA, groupB);
            _combat.StoreGroupInitiative(sortedBonusInitiative);

            _gs.UISystem.ShowBiomeUIToAll(biomeData.Name, biomeData.Effect, biomeData.Essences[0], biomeData.Essences[1]);
            _gs.UISystem.ShowInitiativeUIToAll(sortedBonusInitiative);

            // send all unit group to client
            var changes = _combat.GetUnitGroupChanges();
            _gs.SetUnitGroupChangesToAll(changes);
            _gs.UISystem.UpdateUnitGroupUIToAll(changes);

            NextGroupInitiative();
        }
    }
                  

    Base GetGroupFaction(List<UnitGroup> groups)
    {
        UnitType unitType = groups[0].GroupType;
        return BaseHelper.GetUnitFaction(unitType);
    }

    void SetBonusInitiative(List<UnitGroup> groups, int bonus)
    {
        foreach (UnitGroup group in groups)
        {
            group.SetBonusInitiative(bonus);
        }
    }

    List<UnitGroup> SortGroupInitiative(List<UnitGroup> groupA, List<UnitGroup> groupB)
    {
        List<UnitGroup> sortedList = new(groupA);
        sortedList.AddRange(groupB);

        sortedList.Sort((a, b) =>
        {
            int initiativeA = a.Initiative + a.BonusInitiative;
            int initiativeB = b.Initiative + b.BonusInitiative;

            return initiativeB.CompareTo(initiativeA);
        });

        return sortedList;
    }


    public void Handle(AC_AttackGroupCommand command)
    {
        _combat.AttackGroup(command.DefaultGUID, command.TargetGUID);

        var changes = _combat.GetUnitGroupChanges();
        _gs.SetUnitGroupChangesToAll(changes);
        _gs.UISystem.UpdateUnitGroupUIToAll(changes);

        _gs.CSM.SwitchPlayerState(command.PlayerID, GameplayState.Waiting);

        NextGroupInitiative();
    }

    public void Handle(AC_SupportGroupCommand command)
    {
        _combat.SupportGroup(command.DefaultGUID, command.TargetGUID, command.IsAttack);

        var changes = _combat.GetUnitGroupChanges();
        _gs.SetUnitGroupChangesToAll(changes);
        _gs.UISystem.UpdateUnitGroupUIToAll(changes);

        _gs.CSM.SwitchPlayerState(command.PlayerID, GameplayState.Waiting);

        NextGroupInitiative();
    }

    void NextGroupInitiative()
    {
        if (_combat.IsInitiativeQueueDone())
        {
            _gs.UISystem.ShowEndRoundUIToAll();
            return;
        }

        UnitGroup group = _combat.GetNextGroupInitiative();
        Debug.Log("Initiative: " + group.Initiative);

        _gs.CSM.SetUnitGroup(group.PlayerID, new() { group.GUID });
        _gs.CSM.SwitchPlayerState(group.PlayerID, GameplayState.Play);
    }

    public void Handle(AC_EndRoundCommand command)
    {
        _combat.SetPlayerEndRound(command.PlayerID, command.IsContinue);

        if (_combat.HasAllPlayersEndRound())
        {
            _combat.GetPlayerIDs(out PlayerID playerA, out PlayerID playerB);
            _combat.GetPlayerEndRoundIsContinue(out bool continueA, out bool continueB);
            _combat.ResetEndRound();

            if (continueA && !continueB)
            {
                // A backstab
            }
            else if (!continueA && continueB)
            {
                // B backstab
            }
            else if (continueA && continueB)
            {
                // reset queue
                _combat.ResetGroupInitiative();
                NextGroupInitiative();
            }
            else
            {
                // retreat no backstab
            }
        }
    }
}
