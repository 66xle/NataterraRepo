using PurrNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TGS;
using UnityEngine;

public class MapStateMachine : NetworkBehaviour
{
    [Header("References")]
    public GameplaySystem GS;
    [SerializeField] LayerMask TerrainLayer;
    public LayerMask UILayer;

    TerrainGridSystem _tgs;
    ServerMap _serverMap;
    List<HexCellState> _state;
    FactionState _factionState;
    Dictionary<string, GameObject> _unitObjects;
    Dictionary<UnitType, UnitData> _dictOfUnits;
    Dictionary<PlayerID, Base> _dictFaction;

    Cell _selectedCell;
    GameObject _movementBorder;
    DijkstraResult _movementResult;
    PlayerID _localPlayerID;

    VictoryCondition _victory;

    List<Unit> _selectedUnits = new();

    public VictoryCondition VictoryCondition { get { return _victory; } set { _victory = value; } }

    public Dictionary<UnitType, UnitData> DictOfUnits { get { return _dictOfUnits; } }
    public FactionState FactionState { get { return _factionState; } }

    public PlayerID LocalPlayerID { get { return _localPlayerID; } }
    public Cell SelectedCell { get { return _selectedCell; } set { _selectedCell = value; } }
    public GameObject MovementBorder { get { return _movementBorder; } set { _movementBorder = value; } }
    public DijkstraResult MovementResult { get { return _movementResult; } set { _movementResult = value; } }
    public List<Unit> SelectedUnits { get { return _selectedUnits; } set { _selectedUnits = value; } }

    public Action OnSelectCell;

    public Action<int> OnBattleComplete;

    public Action<Unit> OnUnitSelect;
    public Action<Unit> OnUnitDeselect;

    public Action<UnitType> OnUnitPurchase;
    public Action<UnitType> OnUnitRefund;

    public Action<List<Unit>> OnSelectUnit;
    public Action OnEndPhase;
    public Action OnRequestEndPhase;


    private void Awake()
    {
        InstanceHandler.RegisterInstance(this);
    }

    private void OnDestory()
    {
        InstanceHandler.UnregisterInstance<MapStateMachine>();
    }

    public void SetupServer(Dictionary<UnitType, UnitData> dictUnits, List<HexCellState> state)
    {
        MapData mapData = GameManager.Instance.MapData;
        SetupGrid(mapData);

        SetupServerMap(mapData, state, dictUnits);

        GS.Setup();
    }

    public async Task SetupClient(Dictionary<UnitType, UnitData> dictUnits)
    {
        _dictOfUnits = dictUnits;
        _unitObjects = new();

        ClientRuntime client = await SetupClientOnServer();
        _factionState = client.FactionState;
        _state = client.MapState;
        _localPlayerID = client.ID;

        if (!isHost)
        {
            MapData mapData = GameManager.Instance.MapData;
            SetupGrid(mapData);

            GS.Setup();
        }

        Base faction = await GetBase();
        GS.UISystem.Setup(faction);
        GS.PathSystem.Setup();

        await LoadClientMap();
    }

    void SetupServerMap(MapData mapData, List<HexCellState> state, Dictionary<UnitType, UnitData> dictOfUnits)
    {
        List<FactionData> factionData = GameManager.Instance.ListOfFactions;

        ServerMapWrapper wrapper = new ServerMapWrapper(state, _tgs.cells, mapData.bases, factionData, dictOfUnits);
        _serverMap = new ServerMap();
        _serverMap.Init(wrapper, GS);
    }

    void SetupGrid(MapData mapData)
    {
        // Get terrain with layer
        foreach (Terrain terrain in Terrain.activeTerrains)
        {
            if ((1 << terrain.gameObject.layer & TerrainLayer.value) == 0) continue;

            _tgs = terrain.gameObject.AddTerrainGridSystem();
            break;
        }

        _tgs.gridTopology = GridTopology.Hexagonal;
        _tgs.SetGridSize(mapData.row, mapData.column);
        _tgs.SetNumTerritories(0, false);
        _tgs.highlightMode = HighlightMode.None;
        _tgs.overlayMode = OverlayMode.Overlay;
        _tgs.cellBorderThickness = 10f;
        _tgs.gridLinesIgnoreDepth = true;

        _tgs.Redraw();

        _tgs.SetGridType(GridTopology.Irregular);
        _tgs.RegenerateFlatToppedHexagonalGrid(mapData.ConvertToCells());
        _tgs.CellsUpdateBounds();
        _tgs.CellsUpdateNeighbours();
        _tgs.RedrawCells(_tgs.cells);
    }

    public void AddFaction(PlayerID playerID, Base facton)
    {
        _serverMap.AddFaction(playerID, facton);
    }

    public void SetFaction(Dictionary<PlayerID, Base> dictFactions)
    {
        _dictFaction = dictFactions;
    }

    [ServerRpc]
    async Task<ClientRuntime> SetupClientOnServer(RPCInfo info = default)
    {
        ClientRuntime client = new();

        AssignPlayerToFaction(info.sender);
        client.ID = info.sender;
        client.MapState = _serverMap.GetMap();
        client.FactionState = _serverMap.GetFactionState(info.sender);

        _serverMap.AddVictoryCondition(info.sender, GameManager.Instance.ListOfVictoryConditions);


        return client;
    }

    [ServerRpc]
    async Task LoadClientMap(RPCInfo info = default)
    {
        _serverMap.LoadClientMap(info.sender);
    }

    [ServerRpc]
    async Task<Base> GetBase(RPCInfo info = default)
    {
        return _serverMap.GetBase(info.sender);
    }

    void AssignPlayerToFaction(PlayerID playerID)
    {
        List<FactionData> factions = GameManager.Instance.ListOfFactions;
        FactionData data = factions[(int)playerID.id.value - 1];

        Debug.Log($"Player {playerID} Faction: {data.Settings.Faction}");

        _serverMap.AddFaction(playerID, data.Settings.Faction);
    }

    [ServerRpc]
    public void SendCommandToServer(IActionCommand command, RPCInfo info = default)
    {
        if (command == null)
            return;

        command.PlayerID = info.sender;

        _serverMap.HandleCommand(command);
    }

    [TargetRpc]
    public void EndPhaseForClient(PlayerID playerID)
    {
        OnEndPhase?.Invoke();
    }

    // TEMP METHOD FOR COMBAT
    [ServerRpc]
    public void ServerBattleComplete(Base winner, Base loser, int cellIndex)
    {
        PlayerID? winnerID = _serverMap.GetPlayerID(winner);
        PlayerID? loserID = _serverMap.GetPlayerID(loser);
        if (loserID == null || winnerID == null)
        {
            Debug.LogError("[MSM] ServerBattleComplete: Cannot find winner/loser ID");
            return;
        }

        List<HexCellState> state = _serverMap.GetMap();
        Dictionary<UnitType, Group> dictGroups = state[cellIndex].DictOfGroups[loserID.Value];

        List<string> guids = new();
        foreach (UnitType type in dictGroups.Keys)
        {
            foreach (Unit unit in dictGroups[type].ListOfUnits)
            {
                GameObject unitObj = _unitObjects[unit.GUID];
                guids.Add(unit.GUID);
            }
        }

        _serverMap.BattleComplete(winnerID.Value, loserID.Value, cellIndex);
        GS.UnitSystem.DestroyUnitObjects(guids);
    }

    public Base GetFaction(PlayerID playerID)
    {
        return _dictFaction[playerID];
    }

    public void SetFactionState(FactionState state)
    {
        _factionState = state;
    }

    public void SetCellState(HexCellState cellState, int cellIndex)
    {
        _state[cellIndex] = cellState;
    }

    public List<HexCellState> GetState()
    {
        return _state;
    }

    public void AddUnitObject(string guid, GameObject obj)
    {
        _unitObjects.Add(guid, obj);
    }


    public GameObject GetUnitObject(string guid)
    {
        return _unitObjects[guid];
    }


    public GameObject GetUnitPrefab(UnitType type)
    {
        return _dictOfUnits[type].Prefab;
    }

    public int GetFoodCost(UnitType type)
    {
        return _dictOfUnits[type].FoodCost;
    }

    public int GetWoodCost(UnitType type)
    {
        return _dictOfUnits[type].WoodCost;
    }

    public int GetMetalCost(UnitType type)
    {
        return _dictOfUnits[type].MetalCost;
    }



    public bool UnitExistOnCell(int cellIndex)
    {
        return _state[cellIndex].DictOfGroups.Count == 0 ? false : true;
    }

    public List<Unit> GetUnitList(int cellIndex)
    {
        List<UnitType> unitTypes = _state[cellIndex].DictOfGroups[_localPlayerID].Keys.ToList();

        return _state[cellIndex].DictOfGroups[_localPlayerID][unitTypes[0]].ListOfUnits;
    }

    public Dictionary<UnitType, Group> GetDictOfUnitTypes(int cellIndex)
    {
        return _state[cellIndex].DictOfGroups[_localPlayerID];
    }


    public int GetOrigin(List<Unit> units, int selectedIndex, out bool IsOrigin)
    {
        int origin = units[0].CellOrigin;
        IsOrigin = true;

        for (int i = 1; i < units.Count; i++)
        {
            if (units[i].CellOrigin == origin)
                continue;

            IsOrigin = false;
            return selectedIndex;
        }

        return origin;
    }

    public int GetLowestMovement(List<Unit> units, bool isOrigin)
    {
        if (isOrigin)
            return units[0].Movement;

        int currentMovement = units[0].CurrentMovement;

        // Get the lowest avaliable movement
        for (int i = 1; i < units.Count; i++)
        {
            if (units[i].CurrentMovement < currentMovement)
                currentMovement = units[i].CurrentMovement;
        }

        return currentMovement;
    }


    public void RemoveMovementBorder()
    {
        Destroy(MovementBorder);
    }


    public DijkstraResult CalculateMovementRange(PlayerID id, int startCell, int maxMovement, List<Cell> cells, List<HexCellState> state, bool flying = false)
    {
        const int ConsumeRemainingMovement = -1;
        DijkstraResult result = new DijkstraResult();

        List<int> open = new();

        open.Add(startCell);

        result.Cost[startCell] = 0;
        result.Parent[startCell] = -1;

        while (open.Count > 0)
        {
            // Find the node with the lowest cost
            int current = open[0];

            for (int i = 1; i < open.Count; i++)
            {
                if (result.Cost[open[i]] < result.Cost[current])
                    current = open[i];
            }

            open.Remove(current);

            int currentCost = result.Cost[current];

            if (currentCost >= maxMovement)
                continue;

            Cell cell = cells[current];

            foreach (Cell neighbour in cell.neighbours)
            {
                if (!CanEnter(neighbour, state[neighbour.index], flying))
                    continue;

                int movementCost = GetMovementCost(id, neighbour, state[neighbour.index], flying);

                if (movementCost == ConsumeRemainingMovement)
                    movementCost = maxMovement - currentCost;

                int newCost = currentCost + movementCost;

                if (newCost > maxMovement)
                    continue;

                if (!result.Cost.TryGetValue(neighbour.index, out int oldCost) ||
                    newCost < oldCost)
                {
                    result.Cost[neighbour.index] = newCost;
                    result.Parent[neighbour.index] = current;

                    if (!open.Contains(neighbour.index))
                        open.Add(neighbour.index);
                }
            }
        }

        return result;
    }

    bool CanEnter(Cell cell, HexCellState cellState, bool flying)
    {
        if (cellState.Biome == Biome.Lake && flying)
            return true;

        if (!cell.canCross)
            return false;

        return true;
    }

    int GetMovementCost(PlayerID id, Cell cell, HexCellState cellState, bool flying)
    {
        // Check if combat is happening on this cell

        // Check if enemy is on cell
        if (!cellState.DictOfGroups.ContainsKey(id) && cellState.DictOfGroups.Count > 0)
            return -1;

        // If ground check if cell is a mountain
        if (cellState.Biome == Biome.Mountain && !flying)
            return -1;

        return 1;
    }

    public List<int> FindShortestPathWithinMovementRange(int startCell, int destination, List<Cell> cells, List<HexCellState> state, DijkstraResult movementRange, PlayerID id, bool flying = false)
    {
        Queue<int> open = new();
        HashSet<int> visited = new();
        Dictionary<int, int> parent = new();

        open.Enqueue(startCell);
        visited.Add(startCell);
        parent[startCell] = -1;

        while (open.Count > 0)
        {
            int current = open.Dequeue();

            if (current == destination)
                break;

            Cell cell = cells[current];

            foreach (Cell neighbour in cell.neighbours)
            {
                int neighbourIndex = neighbour.index;

                // Must remain inside the original movement range.
                if (!movementRange.Contains(neighbourIndex))
                    continue;

                // Already visited.
                if (visited.Contains(neighbourIndex))
                    continue;

                HexCellState neighbourState = state[neighbourIndex];

                if (neighbourIndex != destination)
                {
                    int movementCost = GetMovementCost(id, neighbour, neighbourState, flying);

                    if (movementCost == -1)
                        continue;
                }

                visited.Add(neighbourIndex);
                parent[neighbourIndex] = current;
                open.Enqueue(neighbourIndex);
            }
        }

        if (!visited.Contains(destination))
            return new List<int>();

        List<int> path = new();
        int currentCell = destination;

        while (currentCell != -1)
        {
            path.Add(currentCell);
            currentCell = parent[currentCell];
        }

        path.Reverse();

        return path;
    }
}
