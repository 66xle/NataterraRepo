
#if UNITY_EDITOR
using PurrNet;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TGS;
using UnityEngine;

public class CombatTestingManager : StateMachineManager
{
    public List<UnitData> playerAUnits;
    public List<UnitData> playerBUnits;
    public Biome biome;

    GameplayBaseState _currentState;
    GameplayStateFactory _states;

    Server _server;

    protected override void OnSpawned(bool asServer)
    {
        Debug.Log("Setup Subscribe");

        if (!asServer)
        {
            SetupClient();
            return;
        } 

        ServerSetup();
    }

    void SetupClient()
    {
        if (!isHost)
        {
            RegisterType.RegisterEnum<UnitType>();
            RegisterType.RegisterEnum<Base>();
            RegisterType.RegisterEnum<Essence>();
        }

        CombatCtx.StoreDataOnClient(CreateDictDatabase(), GameplaySystem);
        CombatCtx.GS.UISystem.SetupTest();

        SetupStateMachine();
        if (networkManager.playerCount == 2)
        {
            StartCombat();
        }
    }

    [ServerRpc]
    void StartCombat()
    {
        PlayerID playerA = networkManager.players[0];
        PlayerID playerB = networkManager.players[1];

        List<Group> unitsA = GetUnits(playerAUnits);
        List<Group> unitsB = GetUnits(playerBUnits);

        _server.AddFaction(playerA, Base.Beasts);
        _server.AddFaction(playerB, Base.Velathi);

        _server.SetupCombat(playerA, playerB, unitsA, unitsB, biome);
    }

    void ServerSetup()
    {
        Debug.Log("Server Setup");

        RegisterType.RegisterEnum<UnitType>();
        RegisterType.RegisterEnum<Base>();
        RegisterType.RegisterEnum<Essence>();

        GameplaySystem.Setup();

        ServerMapWrapper map = new(null, null, null, new(), null);
        ServerCombatWrapper combat = new ServerCombatWrapper(CreateDictDatabase(), CreateEssenceDatabase(), CreateCombatBiomeDatabase());
        _server = new Server();
        _server.Init(map, combat, GameplaySystem);

        CombatCtx.SetupServer(GameplaySystem, _server);
    }

    List<Group> GetUnits(List<UnitData> unitDatas)
    {
        List<Group> groups = new();

        UnitType? type = null;
        foreach (UnitData data in unitDatas)
        {
            Unit unit = new Unit(data, 0);
            
            if (type == null || type.Value != data.UnitType || unit.Group == groups[groups.Count - 1].ListOfUnits.Count)
            {
                type = data.UnitType;

                Group group = new Group(unit);
                groups.Add(group);
            }
            else
            {
                groups[groups.Count - 1].ListOfUnits.Add(unit);
            }
        }

        return groups;
    }


    void SetupStateMachine()
    {
        _states = new GameplayStateFactory(this);
        _currentState = new SMC_CombatState(this, _states);
        _currentState.EnterState();
    }

    void Update()
    {
        if (_currentState == null) return;

        _currentState.UpdateStates();
    }

}

#endif