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

    public GroupData(PlayerID playerID, string guid, int unitAmount, UnitType unitType, Vector3 position)
    {
        PlayerID = playerID;
        GUID = guid;
        UnitAmount = unitAmount;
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

            groupB.Clear();
            groupDataB.Clear();
            int bonusInitiativeB = 0;


            _gs.CombatSystem.SpawnUnitsToAll(groupDataA, groupDataB);


            List<Group> sortedInitiative = SortGroupInitiative(groupA, groupB);
            _gs.UISystem.ShowInitiativeUIToAll(sortedInitiative);


            Base factionA = GetGroupFaction(groupA);
            //Base factionB = GetGroupFaction(groupB);

            BiomeData biomeData = _combat.DrawBiomeData();
            int bonusInitiativeA = _combat.GetBiomeModifier(biomeData, factionA);
            //int bonusInitiativeB = _combat.GetBiomeModifier(biomeData, factionB);

            SetBonusInitiative(groupA, bonusInitiativeA);
            SetBonusInitiative(groupB, bonusInitiativeB);

            List<Group> sortedBonusInitiative = SortGroupInitiative(groupA, groupB);
            _combat.StoreGroupInitiative(sortedBonusInitiative);

            _gs.UISystem.ShowBiomeUIToAll(biomeData.Name, biomeData.Effect, biomeData.Essences[0], biomeData.Essences[1]);
            _gs.UISystem.ShowInitiativeUIToAll(sortedBonusInitiative);

            UnitGroup group = _combat.GetNextGroupInitiative();
            _gs.CSM.SetUnitGroup(group.PlayerID, new() { group.GUID });
            _gs.CSM.SwitchPlayerState(group.PlayerID, GameplayState.Play);
        }
    }
                  

    public Base GetGroupFaction(List<Group> groups)
    {
        UnitType unitType = groups[0].GroupType;
        return BaseHelper.GetUnitFaction(unitType);
    }

    void SetBonusInitiative(List<Group> groups, int bonus)
    {
        foreach (Group group in groups)
        {
            group.SetBonusInitiative(bonus);
        }
    }

    List<Group> SortGroupInitiative(List<Group> groupA, List<Group> groupB)
    {
        List<Group> sortedList = new(groupA);
        sortedList.AddRange(groupB);

        sortedList.Sort((a, b) =>
        {
            int initiativeA = a.Initiative + a.BonusInitiative;
            int initiativeB = b.Initiative + b.BonusInitiative;

            return initiativeB.CompareTo(initiativeA);
        });

        return sortedList;
    }
}
