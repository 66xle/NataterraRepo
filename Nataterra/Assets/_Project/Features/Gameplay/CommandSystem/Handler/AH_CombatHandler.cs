using PurrNet;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Rendering.DebugUI;

public struct GroupData
{
    public UnitType UnitType;
    public Vector3 Position;

    public GroupData(UnitType unitType, Vector3 position)
    {
        UnitType = unitType;
        Position = position;
    }
}


public class AH_CombatHandler : IActionHandler<AC_ClientReadyCommand>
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
        _combat.SetPlayerReady(command.PlayerID, command.DictGroups);
        _gs.CSM.SwitchPlayerState(command.PlayerID, GameplayState.Waiting);

        if (_combat.IsAllPlayersReady())
        {
            // create the units on the server
            _combat.GetPlayerGroups(out List<Group> groupA, out List<Group> groupB);

            // spawn units on client
            _combat.GetPlayerGroupData(out List<GroupData> groupDataA, out List<GroupData> groupDataB);
            _gs.CombatSystem.SpawnUnitsToAll(groupDataA, groupDataB);


            List<Group> sortedInitiative = SortGroupInitiative(groupA, groupB);
            _gs.UISystem.ShowInitiativeUIToAll(sortedInitiative);

            _combat.StoreGroupInitiative(sortedInitiative);


            Base factionA = GetGroupFaction(groupA);
            Base factionB = GetGroupFaction(groupB);
            int bonusInitiativeA = _combat.GetBiomeModifier(factionA);
            int bonusInitiativeB = _combat.GetBiomeModifier(factionB);

            sortedInitiative = SortGroupInitiative(groupA, groupB, bonusInitiativeA, bonusInitiativeB);

            _combat.StoreGroupInitiative(sortedInitiative);
        }
    }
                  

    public Base GetGroupFaction(List<Group> groups)
    {
        UnitType unitType = groups[0].GroupType;
        return BaseHelper.GetUnitFaction(unitType);
    }

    List<Group> SortGroupInitiative(List<Group> groupA, List<Group> groupB, int bonusInitiativeA = 0, int bonusInitiativeB = 0)
    {
        List<Group> sortedList = new(groupA);
        sortedList.AddRange(groupB);

        sortedList.Sort((a, b) =>
        {
            int initiativeA = a.Initiative + (groupA.Contains(a) ? bonusInitiativeA : bonusInitiativeB);
            int initiativeB = b.Initiative + (groupA.Contains(b) ? bonusInitiativeA : bonusInitiativeB);

            return initiativeB.CompareTo(initiativeA);
        });

        return sortedList;
    }
}
