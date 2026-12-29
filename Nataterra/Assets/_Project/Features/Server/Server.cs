using PurrNet;
using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.VisualScripting;

public class Server
{
    ServerMapWrapper _map;
    ServerCombatWrapper _combat;
    GameplaySystem _gs;

    private CommandProcessor _commandProcessor = new();

    public void Init(ServerMapWrapper map, ServerCombatWrapper combat, GameplaySystem GS)
    {
        _map = map;
        _combat = combat;
        _gs = GS;

        _map.OnVictoryComplete += PlayerVictory;
        _map.OnMoveUnit += BaseCaptured;

        _commandProcessor.Register<AC_UnitInitialSpawnCommand>(new AH_UnitHandler(_gs, _map));
        _commandProcessor.Register<AC_UnitMoveCommand>(new AH_UnitHandler(_gs, _map));
        _commandProcessor.Register<AC_PhaseEndPhaseCommand>(new AH_PhaseHandler(_gs, _map));

        _commandProcessor.Register<AC_ClientReadyCommand>(new AH_CombatHandler(_gs, _combat));
        _commandProcessor.Register<AC_AttackGroupCommand>(new AH_CombatHandler(_gs, _combat));
        _commandProcessor.Register<AC_SupportGroupCommand>(new AH_CombatHandler(_gs, _combat));

        _commandProcessor.Register<AC_EndRoundCommand>(new AH_CombatHandler(_gs, _combat));
    }

    public void HandleCommand(IActionCommand command)
    {
        _commandProcessor.Process(command);
    }

    #region Map

    public void BattleComplete(PlayerID winner, PlayerID loser, int cellIndex)
    {
        _map.RemovePlayerUnits(loser, cellIndex);
        _map.EvaluateCombatCell(winner, cellIndex);

        _gs.UISystem.ShowCombatIconToAll(cellIndex, false);
        _gs.SetStateChanges(_map.GetStateChanges());

        _map.OnBattleComplete?.Invoke(winner, _map);

        BaseCaptured(winner, cellIndex);
    }

    void PlayerVictory(VictoryCondition victory)
    {
        _gs.PlayerVictoryToAll(victory);
    }

    void BaseCaptured(PlayerID playerCapturing, int cellIndex, ServerMapWrapper map = null)
    {
        Base baseCaptured = _map.GetBaseFromCellIndex(cellIndex);
        if (baseCaptured == Base.None)
            return;

        if (_map.IsInCombatState(cellIndex))
            return;

        PlayerID? removePlayer = _map.GetPlayerID(baseCaptured);
        if (removePlayer == null || removePlayer.Value == playerCapturing)
            return;

        _map.RemovePlayerFromQueue(removePlayer.Value);

        if (_map.PlayersAlive > 1)
        {
            // Remove all players units
            
            // End player turn if current player

            return;
        }
        
        _map.OnLastPlayerStanding?.Invoke(_map.CurrentPlayerTurn, _map);
    }

    public PlayerID? GetPlayerID(Base faction)
    {
        return _map.GetPlayerID(faction);
    }

    public void LoadClientMap(PlayerID id)
    {
        List<string> GUIDs = new();
        List<UnitType> types = new();
        List<int> indexs = new();

        List<HexCellState> state = _map.GetState();

        for (int i = 0; i < state.Count; i++)
        {
            if (state[i].DictOfGroups.Count == 0) continue;

            foreach (PlayerID playerID in state[i].DictOfGroups.Keys)
            {
                foreach (UnitType type in state[i].DictOfGroups[playerID].Keys)
                {
                    foreach (Unit unit in state[i].DictOfGroups[playerID][type].ListOfUnits)
                    {
                        GUIDs.Add(unit.GUID);
                        types.Add(type);
                        indexs.Add(i);
                    }
                }
            }
        }

        _gs.UnitSystem.SpawnUnitToClient(id, types, GUIDs, indexs);

        if (_gs.networkManager.playerCount > 1)
            _gs.UISystem.ShowPhaseTitleClient(id, _map.GetPhaseState());

    }

    public List<HexCellState> GetMap()
    {
        return _map.GetState();
    }

    public FactionState GetFactionState(PlayerID playerID)
    {
        return _map.GetFactionState(playerID);
    }

    public Base GetBase(PlayerID playerID)
    {
        return _map.GetFaction(playerID);
    }

    public void AddFaction(PlayerID playerID, Base facton)
    {
        _map.AddFaction(playerID, facton);

        // update to all clients
        _gs.SetFaction(_map.GetFactionDict());
    }

    public void AddVictoryCondition(PlayerID player, List<VictoryConditionData> victories)
    {
        _map.AddVictoryCondition(player, victories);
    }

    #endregion

    #region Combat

    public void SetupCombat(PlayerID playerA, PlayerID playerB, List<Group> unitsA, List<Group> unitsB, Biome biome)
    {
        _combat.SetBiome(biome);

        GroupPositioningManager manager = InstanceHandler.GetInstance<GroupPositioningManager>();

        ConvertToDictWithID(unitsA, unitsB, out Dictionary<string, Group> dictGroupA, out Dictionary<string, Group> dictGroupB);

        _combat.StorePlayerFaction(playerA, _map.GetFaction(playerA));
        //_combat.StorePlayerFaction(playerB, _map.GetFaction(playerB));

        // store list of units on server
        _combat.StorePlayerGroups(playerA, dictGroupA);
        //_combat.StorePlayerUnits(playerB, dictGroupB);
        

        _combat.StorePlayerGroupPosition(playerA, manager, GroupPosition.A);
        //_combat.StorePlayerGroupPosition(playerB, manager, GroupPosition.B);

        // wait until player are initialised in scene
        _combat.SetupClient(playerA);
        //_combat.SetupClient(playerB);

        _gs.CSM.SetupClient(playerA, dictGroupA, GroupPosition.A);
        //_gs.CSM.SetupClient(playerB, dictGroupB, GroupPosition.B);


        _gs.SetUnitGroupChanges(_combat.GetUnitGroupChanges());

        _gs.CSM.SwitchPlayerState(playerA, GameplayState.Prep);
        //_gs.CSM.SwitchPlayerState(playerB, GameplayState.Prep);


        


        // Load scene
        // await load scene
        // await Get Unit position data
        // assign units
    }

    void ConvertToDictWithID(List<Group> unitsA, List<Group> unitsB, out Dictionary<string, Group> dictGroupA, out Dictionary<string, Group> dictGroupB)
    {
        dictGroupA = new();
        dictGroupB = new();

        GroupPositioning groupA = _gs.CSM.GroupPositioningManager.GroupA;
        GroupPositioning groupB = _gs.CSM.GroupPositioningManager.GroupB;

        SetupGroups(dictGroupA, unitsA, groupA);
        SetupGroups(dictGroupB, unitsB, groupB);
    }

    void SetupGroups(Dictionary<string, Group> dictGroup, List<Group> groups, GroupPositioning groupPositioning)
    {
        foreach (Group group in groups)
        {
            dictGroup.Add(group.GUID, group);

            if (group.ListOfUnits.Count > group.MaxGroup)
            {
                CreateGroupOverflow(group, dictGroup);
            }
        }
    }

    void CreateGroupOverflow(Group group, Dictionary<string, Group> dictGroup)
    {
        Group newGroup = new();

        while (group.ListOfUnits.Count > group.MaxGroup)
        {
            Unit unit = group.ListOfUnits[group.ListOfUnits.Count - 1];
            group.ListOfUnits.Remove(unit);

            newGroup.ListOfUnits.Add(unit);
        }

        dictGroup.Add(newGroup.GUID, newGroup);

        if (newGroup.ListOfUnits.Count > newGroup.MaxGroup)
        {
            CreateGroupOverflow(newGroup, dictGroup);
        }
    }

    #endregion
}
