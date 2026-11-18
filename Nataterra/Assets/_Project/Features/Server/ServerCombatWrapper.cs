using PurrNet;
using System.Collections.Generic;
using UnityEngine;

public class ServerCombatWrapper 
{
    Dictionary<PlayerID, List<Group>> _dictGroup; 

    Dictionary<UnitType, UnitData> _dictUnitData;
    Dictionary<PlayerID, bool> _clientReady;
    List<PlayerID> _queue;

    public PlayerID GetCurrentPlayer { get { return _queue[0]; } }

    public ServerCombatWrapper(Dictionary<UnitType, UnitData> dictUnitData)
    {
        _dictUnitData = dictUnitData;
        _dictGroup = new();
        _clientReady = new();
        _queue = new();
    }

    public void SetupClient(PlayerID playerID)
    {
        _clientReady.Add(playerID, false);
        _queue.Add(playerID);
    }

    public void SetPlayerReady(PlayerID playerID)
    {
        _clientReady[playerID] = true;
    }

    public bool IsAllPlayersReady()
    {
        foreach (bool value in _clientReady.Values)
        {
            if (!value) return false;
        }

        return true;
    }


    public GameObject GetUnitPrefab(UnitType type)
    {
        return _dictUnitData[type].CombatPrefab;
    }

    public void StorePlayerUnits(PlayerID playerID, List<Group> units)
    {
        _dictGroup.Add(playerID, units);
    }
}
