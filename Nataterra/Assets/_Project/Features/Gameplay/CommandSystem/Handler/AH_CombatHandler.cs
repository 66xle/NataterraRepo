using System.Collections.Generic;
using PurrNet;
using UnityEngine;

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
            //_combat.GetPlayerGroupData(out List<GroupData> groupDataA, out List<GroupData> groupDataB);
            //_gs.CombatSystem.SpawnUnitsToAll(groupDataA, groupDataB);

            List<Group> sortedInitiative = SortGroupInitiative(groupA, groupB);
            _gs.UISystem.ShowInitiativeUIToAll(sortedInitiative);

            // initialise combat initiative
            // Add biome initiative modifiers
        }
    }
                                                                 
    List<Group> SortGroupInitiative(List<Group> groupA, List<Group> groupB)
    {
        List<Group> sortedList = new(groupA);
        sortedList.AddRange(groupB);

        sortedList.Sort((a, b) => b.Initiative.CompareTo(a.Initiative));

        return sortedList;
    }
}
