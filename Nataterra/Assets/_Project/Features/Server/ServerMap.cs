using PurrNet;
using System;
using System.Collections.Generic;
using System.Windows.Input;
using TGS;
using Unity.VisualScripting;
using UnityEngine;
using static System.Collections.Specialized.BitVector32;

public class ServerMap
{
    ServerMapWrapper _map;
    GameplaySystem _gs;

    private CommandProcessor _commandProcessor = new();

    public void Init(ServerMapWrapper wrapper, GameplaySystem GS)
    {
        _map = wrapper;
        _gs = GS;

        _map.OnVictoryComplete += PlayerVictory;

        _commandProcessor.Register<AC_UnitInitialSpawnCommand>(new AH_UnitHandler(_gs, _map));
        _commandProcessor.Register<AC_UnitMoveCommand>(new AH_UnitHandler(_gs, _map));

        _commandProcessor.Register<AC_PhaseEndPhaseCommand>(new AH_PhaseHandler(_gs, _map));
    }

    public void HandleCommand(IActionCommand command)
    {
        _commandProcessor.Process(command);
    }

    public void BattleComplete(PlayerID winner, PlayerID loser, int cellIndex)
    {
        _map.RemovePlayerUnits(loser, cellIndex);
        _map.EvaluateCombatCell(winner, cellIndex);

        _gs.UISystem.ShowCombatIconToAll(cellIndex, false);
        _gs.SetStateChanges(_map.GetStateChanges());

        _map.OnBattleComplete?.Invoke(winner, _map);
    }

    void PlayerVictory(VictoryCondition victory)
    {
        _gs.PlayerVictoryToAll(victory);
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
}
