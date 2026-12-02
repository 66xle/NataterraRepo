using Alchemy.Inspector;
using PurrNet;
using System.Collections.Generic;
using TGS;
using TMPro;
using UnityEngine;
using PurrNet.Packing;
using PurrNet.Utils;

public class StateMachineManager : NetworkBehaviour
{
    [Header("Debugging")]
    [SerializeField] TMP_Text CellLabelPrefab;
    [SerializeField] Canvas GridCanvas;
    [SerializeField] bool ShowCellIndex = false;

    [Header("References")]
    public MapStateMachine MapCtx;
    public CombatStateMachine CombatCtx;
    public GameplaySystem GameplaySystem;

    GameplayBaseState _currentState;
    GameplayStateFactory _states;

    public GameplayBaseState CurrentState { get { return _currentState; } set { _currentState = value; } }

    protected override void OnSpawned(bool asServer)
    {
        Debug.Log("Setup Subscribe");

        if (!asServer)
        {
            if (isHost)
                ClientSetup();
            else
                SceneInitialize.Instance.Subscribe(ClientSetup);

            return;
        }

        SceneInitialize.Instance.Subscribe(ServerSetup);
    }

    private void OnDestroy()
    {
        SceneInitialize.Instance.Clear();
    }

    async void ClientSetup()
    {
        Debug.Log("Client Setup");

        if (!isHost)
        {
            RegisterType.RegisterEnum<UnitType>();
            RegisterType.RegisterEnum<Base>();

            Debug.Log($"Base hash: {Hasher.GetStableHashU32(typeof(UnitType))}");
            Debug.Log($"Base hash: {Hasher.GetStableHashU32(typeof(Base))}");
        }

        var dictUnits = CreateDictDatabase();

        await MapCtx.SetupClient(dictUnits, GameplaySystem);
        CombatCtx.StoreDataOnClient(dictUnits, GameplaySystem);

        SetupStateMachine();
        OnPlayerJoin();
    }

    void ServerSetup()
    {
        Debug.Log("Server Setup");

        RegisterType.RegisterEnum<UnitType>();
        RegisterType.RegisterEnum<Base>();

        Debug.Log($"Base hash: {Hasher.GetStableHashU32(typeof(UnitType))}");
        Debug.Log($"Base hash: {Hasher.GetStableHashU32(typeof(Base))}");

        List<HexCellState> state = new();

        MapData mapData = GameManager.Instance.MapData;
        foreach (HexCellData data in mapData.hexCells)
        {
            state.Add(new HexCellState(data));
        }

        Dictionary<UnitType, UnitData> dictUnits = CreateDictDatabase();

        GameplaySystem.Setup();
        MapCtx.SetupGrid(mapData);

        List<FactionData> factionData = GameManager.Instance.ListOfFactions;

        TerrainGridSystem tgs = TerrainGridSystem.instance;

        ServerMapWrapper map = new ServerMapWrapper(state, tgs.cells, mapData.bases, factionData, dictUnits);
        ServerCombatWrapper combat = new ServerCombatWrapper(dictUnits, CreateEssenceDatabase(), CreateCombatBiomeDatabase());
        Server server = new Server();
        server.Init(map, combat, GameplaySystem);

        MapCtx.SetupServer(GameplaySystem, server);
        CombatCtx.SetupServer(GameplaySystem, server);

#if UNITY_EDITOR
        if (ShowCellIndex)
        {
            CreateCellLabel();
        }
#endif
    }

    void Update()
    {
        if (_currentState == null) return;

        _currentState.UpdateStates();
    }

    void SetupStateMachine()
    {
        _states = new GameplayStateFactory(this);
        _currentState = new SMM_MapState(this, _states);
        _currentState.EnterState();
    }

    void OnPlayerJoin()
    {
        MapCtx.SendCommandToServer(CreateCommand.UnitInitialSpawn());

        if (networkManager.playerCount == 1)
        {
            MapCtx.SendCommandToServer(CreateCommand.EndPhase());
        }
    }

    protected Dictionary<UnitType, UnitData> CreateDictDatabase()
    {
        Dictionary<UnitType, UnitData> units = new();

        List<FactionData> listOfFactions = GameManager.Instance.ListOfFactions;

        foreach (FactionData faction in listOfFactions)
        {
            foreach (UnitData unit in faction.ListOfUnits)
            {
                units.Add(unit.UnitType, unit);
            }
        }

        return units;
    }

    protected Dictionary<Base, List<Essence>> CreateEssenceDatabase()
    {
        Dictionary<Base, List<Essence>> dictFactionEssence = new();

        List<FactionData> listOfFactions = GameManager.Instance.ListOfFactions;

        foreach (FactionData faction in listOfFactions)
        {
            dictFactionEssence.Add(faction.Settings.Faction, faction.Settings.Essences);
        }

        return dictFactionEssence;
    }

    protected Dictionary<Biome, List<BiomeData>> CreateCombatBiomeDatabase()
    {
        Dictionary<Biome, List<BiomeData>> dictBiomeData = new();

        List<BiomeData> listOfBiomeData = GameManager.Instance.ListOfBiomeData;

        foreach (BiomeData data in listOfBiomeData)
        {
            if (dictBiomeData.ContainsKey(data.Biome))
            {
                dictBiomeData[data.Biome].Add(data);
            }
            else
            {
                dictBiomeData.Add(data.Biome, new() { data });
            }
        }

        return dictBiomeData;
    }

#if UNITY_EDITOR

    void CreateCellLabel()
    {
        for (int i = 0; i < TerrainGridSystem.instance.cellCount; i++)
        {
            int cellIndex = TerrainGridSystem.instance.cells[i].index;
            Vector3 position = TerrainGridSystem.instance.CellGetPosition(cellIndex);

            TMP_Text label = Instantiate<TMP_Text>(CellLabelPrefab);
            label.rectTransform.SetParent(GridCanvas.transform, false);
            label.rectTransform.position = position;

            label.rectTransform.localScale = new Vector3(label.rectTransform.localScale.x * TerrainGridSystem.instance.cellSize.x, label.rectTransform.localScale.z * TerrainGridSystem.instance.cellSize.y, 1f);
            label.text = cellIndex.ToString();
        }
    }
#endif
}
