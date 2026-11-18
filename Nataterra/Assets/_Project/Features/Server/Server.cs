using PurrNet;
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

    
    public void SetupCombat(PlayerID playerA, PlayerID playerB, List<Group> unitsA, List<Group> unitsB)
    {
        // Load scene


        // store list of units on server
        _combat.StorePlayerUnits(playerA, unitsA);
        //_combat.StorePlayerUnits(playerB, unitsB);

        // wait until player are initialised in scene
        _combat.SetupClient(playerA);
        //_combat.SetupClient(playerB);


        _gs.CSM.SetupClient(playerA, unitsA, _gs);
        //_gs.CSM.SetupClient(playerB, unitsB, _gs);
    }

    public void ClientReady(PlayerID playerID)
    {
        _combat.SetPlayerReady(playerID);
        _gs.CSM.SwitchPlayerState(playerID, GameplayState.Waiting);

        if (_combat.IsAllPlayersReady())
        {
            // spawn units

            // initialise combat initiative
            // Add biome initiative modifiers
        }
    }
}
