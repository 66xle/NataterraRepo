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

    GameplayBaseState _currentState;
    GameplayStateFactory _states;

    public GameplayBaseState CurrentState { get { return _currentState; } set { _currentState = value; } }

    protected override void OnSpawned(bool asServer)
    {
        base.OnSpawned();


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

        await MapCtx.SetupClient(CreateDictDatabase());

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

        List<HexCellState> tempState = new();

        MapData mapData = GameManager.Instance.MapData;
        foreach (HexCellData data in mapData.hexCells)
        {
            tempState.Add(new HexCellState(data));
        }

        MapCtx.SetupServer(CreateDictDatabase(), tempState);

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

    Dictionary<UnitType, UnitData> CreateDictDatabase()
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
