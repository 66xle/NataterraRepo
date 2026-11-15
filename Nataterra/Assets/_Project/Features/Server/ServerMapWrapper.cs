using PurrNet;
using PurrNet.Packing;
using System;
using System.Collections.Generic;
using System.Threading;
using TGS;
using UnityEngine;
using static PurrNet.Modules.HierarchyV2;
using static UnityEditor.LightingExplorerTableColumn;
using static UnityEngine.UI.Image;

public struct StateChange
{
    public HexCellState State;
    public int CellIndex;

    public StateChange(HexCellState state, int cellIndex)
    {
        State = state;
        CellIndex = cellIndex;
    }
}


public class ServerMapWrapper
{
    private List<HexCellState> _state;
    private List<int> _stateChanges;
    private List<Cell> _cells;
    private int[] _basesPlaced;
    private GameplayState _phaseState;
    private List<PlayerID> _playerTurnQueue;

    private Dictionary<Base, FactionSettings> _factionSettings;
    private Dictionary<UnitType, UnitData> _dictOfUnits;
    private Dictionary<string, DijkstraResult> _results;
    private Dictionary<PlayerID, Base> _dictFaction;
    private Dictionary<Base, FactionState> _factionState;

    private Dictionary<PlayerID, List<VictoryCondition>> _dictVictory;

    public Dictionary<UnitType, UnitData> DictOfUnits { get { return _dictOfUnits; } }
    public Dictionary<Base, FactionSettings> FactionSettings { get { return _factionSettings; } }
    public PlayerID CurrentPlayerTurn { get { return _playerTurnQueue[0]; } }
    public int PlayersAlive { get { return _playerTurnQueue.Count; } }

    public Action<PlayerID, int, ServerMapWrapper> OnMoveUnit;
    public Action<PlayerID, ServerMapWrapper> OnBattleComplete;

    public Action<VictoryCondition> OnVictoryComplete;
    public Action<PlayerID, ServerMapWrapper> OnLastPlayerStanding;


    public ServerMapWrapper(List<HexCellState> state, List<Cell> cells, int[] basesPlaced, List<FactionData> factionData, Dictionary<UnitType, UnitData> dictOfUnits)
    {
        _state = state;
        _cells = cells;
        _basesPlaced = basesPlaced;
        _dictOfUnits = dictOfUnits;
        _stateChanges = new();
        _factionSettings = new();
        _factionState = new();
        _results = new();
        _dictFaction = new();
        _playerTurnQueue = new();
        _dictVictory = new();

        _phaseState = GameplayState.WaitingForTurn;

        foreach (FactionData data in factionData)
        {
            FactionSettings setting = data.Settings;
            _factionSettings.Add(setting.Faction, setting);
            _factionState.Add(setting.Faction, new FactionState(data.ListOfUnits));
        }
    }

    
    #region Phase State
    public GameplayState GetPhaseState()
    {
        return _phaseState;
    }

    public void SetPhaseState(GameplayState state)
    {
        _phaseState = state;
    }

    #endregion

    #region Faction
    public void AddFaction(PlayerID playerID, Base facton)
    {
        _dictFaction.Add(playerID, facton);

        _playerTurnQueue.Add(playerID);
    }
    public Base GetFaction(PlayerID playerID)
    {
        return _dictFaction[playerID];
    }
    
    public Dictionary<PlayerID, Base> GetFactionDict()
    {
        return _dictFaction;
    }

    public FactionState GetFactionState(PlayerID playerID)
    {
        return _factionState[GetFaction(playerID)];
    }

    #endregion

    #region Units

    // TEMP METHOD FOR LOSING FACTION IN COMBAT
    public void RemovePlayerUnits(PlayerID playerID, int cellIndex)
    {
        _state[cellIndex].DictOfGroups.Remove(playerID);
        AddStateChange(cellIndex);
    }

    public PlayerID? GetPlayerID(Base faction)
    {
        foreach (PlayerID playerID in _dictFaction.Keys)
        {
            Base currentFaction = GetFaction(playerID);
            if (currentFaction != faction)
                continue;

            return playerID;
        }

        Debug.LogError($"[ServerMapWrapper] GetPlayerID: Player ID not found based on faction {faction}");
        return null;
    }

    public List<Unit> GetUnits(PlayerID id, int cellIndex, List<string> guids, List<UnitType> types)
    {
        List<Unit> units = new();

        for (int i = 0; i < guids.Count; i++)
        {
            if (!_state[cellIndex].DictOfGroups.ContainsKey(id))
            {
                Debug.LogError("Server Map Wrapper: GetUnits(): PlayerID not found");
                return null;
            }

            if (!_state[cellIndex].DictOfGroups[id].TryGetValue(types[i], out Group group))
            {
                Debug.LogError("Server Map Wrapper: GetUnits(): Unit Type not found");
                return null;
            }

            if (!Extensions.Contains(group.ListOfUnits, guids[i], g => g.GUID, out Unit unit))
            {
                Debug.LogError("Server Map Wrapper: GetUnits(): Unit's GUID not found");
                return null;
            }

            units.Add(unit);
        }

        return units;
    }


    public string AddUnit(PlayerID id, UnitType type, int cellIndex, Unit unit = null, bool stateChange = true)
    {
        if (stateChange)
            AddStateChange(cellIndex);

        // Reduce avaliable units
        if (_phaseState == GameplayState.DevelopmentPhase)
            _factionState[GetUnitFaction(type)].CurrentUnitAvaliable[type]--;

        UnitData unitData = GetUnitData(type);

        if (unit == null)
            unit = new Unit(unitData, cellIndex);

        string GUID = unit.GUID;


        if (!_state[cellIndex].DictOfGroups.ContainsKey(id))
            _state[cellIndex].DictOfGroups.Add(id, new Dictionary<UnitType, Group>());

        if (_state[cellIndex].DictOfGroups[id].TryGetValue(type, out Group group))
        {
            group.ListOfUnits.Add(unit);
            return GUID;
        }

        _state[cellIndex].DictOfGroups[id].Add(type, new Group(unit));
        return GUID;
    }

    public List<string> AddUnit(PlayerID id, List<UnitType> types, int cellIndex)
    {
        AddStateChange(cellIndex);

        List<string> tempGUIDS = new();

        foreach (UnitType unit in types)
        {
            string guid = AddUnit(id, unit, cellIndex, null, false);
            tempGUIDS.Add(guid);
        }

        return tempGUIDS;
    }


    public void RemoveUnit(PlayerID id, UnitType type, Unit unit, int cellIndex, bool stateChange = true)
    {
        if (stateChange)
            AddStateChange(cellIndex);

        if (!_state[cellIndex].DictOfGroups[id].TryGetValue(type, out Group group))
        {
            Debug.LogError("Server Map Wrapper: RemoveUnit(): Unit Type not found");
            return;
        }

        if (group.ListOfUnits.Count > 1)
        {
            // Remove unit
            group.ListOfUnits.Remove(unit);
            return;
        }

        // Remove unitType dictionary
        _state[cellIndex].DictOfGroups[id].Remove(type);

        if (_state[cellIndex].DictOfGroups[id].Count == 0)
            _state[cellIndex].DictOfGroups.Remove(id);
    }

    public void MoveUnit(PlayerID id, List<Unit> units, int origin, int destination, List<DijkstraResult> listOfResults)
    {
        AddStateChange(origin);
        AddStateChange(destination);

        for (int i = 0; i < units.Count; i++)
        {
            Unit unit = units[i];

            // remove unit from cell
            RemoveUnit(id, unit.UnitType, unit, origin, false);

            // Set unit movement
            int cost = listOfResults[i].GetDestinationCost(destination);
            unit.CurrentMovement = unit.Movement - cost;

            if (unit.CurrentMovement < 0)
            {
                Debug.LogError("Server Map Wrapper: MoveUnit(): Path cost is higher than Unit's movement");
            }

            // add them to map
            AddUnit(id, unit.UnitType, destination, unit, false);
        }
    }


    public bool IsUnitsAvaliable(Base faction, Dictionary<UnitType, int> units)
    {
        foreach (UnitType unitType in units.Keys)
        {
            if (_factionState[faction].CurrentUnitAvaliable[unitType] <= units[unitType])
                return false;
        }

        return true;
    }

    #endregion

    #region Movement

    public void ResetUnitMovementOnCell(PlayerID id, int cellIndex)
    {
        HexCellState cellState = _state[cellIndex];

        if (cellState.DictOfGroups[id].Count == 0) return;

        foreach (UnitType type in cellState.DictOfGroups[id].Keys)
        {
            foreach (Unit unit in cellState.DictOfGroups[id][type].ListOfUnits)
            {
                unit.CurrentMovement = unit.Movement;
                unit.CellOrigin = cellIndex;
            }
        }

        AddStateChange(cellIndex);
    }

    public DijkstraResult GetPathfindingResult(string guid)
    {
        if (_results.TryGetValue(guid, out DijkstraResult result))
        {
            return result;
        }

        return null;
    }

    public void StoreResult(string guid, DijkstraResult result)
    {
        _results.Add(guid, result);
    }

    public void ClearResult()
    {
        _results.Clear();
    }

    public List<Cell> GetCellPath(List<int> path)
    {
        List<Cell> cellPath = new();

        foreach (int index in path)
        {
            cellPath.Add(_cells[index]);
        }

        return cellPath;
    }

    #endregion

    #region Resources
    public void AddResource(Base faction, Resource resource)
    {
        if (resource == Resource.Food)
        {
            _factionState[faction].Food += _factionState[faction].FoodMultiplier;
        }
        else if (resource == Resource.Wood)
        {
            _factionState[faction].Wood += _factionState[faction].WoodMultiplier;
        }
        else if (resource == Resource.Metal)
        {
            _factionState[faction].Metal += _factionState[faction].MetalMultiplier;
        }
    }

    public bool ReduceResources(Base faction, Dictionary<UnitType, int> units)
    {
        int totalCostFood = 0;
        int totalCostWood = 0;
        int totalCostMetal = 0;

        foreach (UnitType unitType in units.Keys)
        {
            totalCostFood += _dictOfUnits[unitType].FoodCost * units[unitType];
            totalCostWood += _dictOfUnits[unitType].WoodCost * units[unitType];
            totalCostMetal += _dictOfUnits[unitType].MetalCost * units[unitType];
        }

        int CurrentFood = _factionState[faction].Food;
        int CurrentWood = _factionState[faction].Wood;
        int CurrentMetal = _factionState[faction].Metal;

        if (CurrentFood >= totalCostFood && CurrentWood >= totalCostWood && CurrentMetal >= totalCostMetal)
        {
            _factionState[faction].Food -= totalCostFood;
            _factionState[faction].Wood -= totalCostWood;
            _factionState[faction].Metal -= totalCostMetal;

            return true;
        }

        return false;
    }
    #endregion


    #region Map State

    public List<StateChange> GetStateChanges()
    {
        List<StateChange> state = new();

        foreach (int index in _stateChanges)
        {
            state.Add(new StateChange(new HexCellState(_state[index]), index));
        }

        _stateChanges.Clear();
        return state;
    }

    private void AddStateChange(int cellIndex)
    {
        if (!_stateChanges.Contains(cellIndex))
        {
            _stateChanges.Add(cellIndex);
        }
    }

    public List<HexCellState> GetState()
    {
        return _state;
    }

    public bool EvaluateCombatCell(PlayerID playerID, int origin, int destination, out bool enableOriginCombatIcon, out bool enableDestinationCombatIcon)
    {
        bool debugOriginState = _state[origin].IsInCombat;
        bool debugDesState = _state[destination].IsInCombat;

        enableOriginCombatIcon = EvaluateCombatCell(playerID, origin);
        enableDestinationCombatIcon = EvaluateCombatCell(playerID, destination);

        Debug.Log($"Origin {origin}: {debugOriginState} -> {enableOriginCombatIcon}");
        Debug.Log($"Destination {destination}: {debugDesState} -> {enableDestinationCombatIcon}");

        return debugOriginState != enableOriginCombatIcon || debugDesState != enableDestinationCombatIcon;
    }

    public bool EvaluateCombatCell(PlayerID playerID, int cellIndex)
    {
        bool isInCombat = _state[cellIndex].IsInCombat;

        if (!isInCombat && _state[cellIndex].DictOfGroups.Keys.Count > 1)
        {
            _state[cellIndex].IsInCombat = true;
            _state[cellIndex].Attacker = playerID;
            AddStateChange(cellIndex);

            isInCombat = true;
        }
        else if (isInCombat && _state[cellIndex].DictOfGroups.Keys.Count == 1)
        {
            _state[cellIndex].IsInCombat = false;
            _state[cellIndex].Attacker = null;
            AddStateChange(cellIndex);

            isInCombat = false;
        }

        return isInCombat;
    }

    public bool IsInCombatState(int cellIndex)
    {
        return _state[cellIndex].IsInCombat;
    }

    #endregion


    #region Faction Helper
    public int GetBaseCellIndex(Base faction)
    {
        return _basesPlaced[(int)faction];
    }

    public Base GetBaseFromCellIndex(int cellIndex)
    {
        for (int i = 0; i < _basesPlaced.Length; i++)
        {
            if (cellIndex == _basesPlaced[i])
                return (Base)i;
        }

        return Base.None;
    }


    private Base GetUnitFaction(UnitType type)
    {
        int index = (int)type;

        if (index >= 100 && index < 200)
            return Base.Beasts;
        else if (index >= 200 && index < 300)
            return Base.Velathi;


        Debug.Log($"ServerMapWrapper: GetUnitFaction(): Base not found for {type}");
        return Base.None;
    }

    #endregion


    #region Victory Condition

    public void AddVictoryCondition(PlayerID player, List<VictoryConditionData> victories)
    {
        List<VictoryCondition> victoryConditions = new();

        foreach (VictoryConditionData data in victories)
        {
            VictoryCondition vc = DetermineVictoryCondition(data);
            victoryConditions.Add(vc);
        }

        _dictVictory.Add(player, victoryConditions);
    }

    VictoryCondition DetermineVictoryCondition(VictoryConditionData data)
    {
        switch (data.Type)
        {
            case VictoryConditionType.BattlefieldDominance:
                return new VC_BattlefieldDominance(data, this);

            default:
                return new VC_LastFactionStanding(data, this);
        }
    }

    #endregion

    public void NextPlayerTurn()
    {
        PlayerID oldPlayer = _playerTurnQueue[0];
        _playerTurnQueue.RemoveAt(0);
        _playerTurnQueue.Add(oldPlayer);
    }

    public void RemovePlayerFromQueue(PlayerID player)
    {
        _playerTurnQueue.Remove(player);
    }


    private UnitData GetUnitData(UnitType type)
    {
        if (!_dictOfUnits.TryGetValue(type, out UnitData data))
        {
            Debug.LogError($"{type} data does not exist in database");
            return null;
        }

        return data;
    }

    public List<Cell> GetCells()
    {
        return _cells;
    }
}
