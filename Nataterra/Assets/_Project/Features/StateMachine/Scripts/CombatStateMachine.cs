using PurrNet;
using System.Collections.Generic;
using System;
using UnityEngine;

public class CombatStateMachine : NetworkBehaviour
{
    GameplaySystem _gameplaySystem;
    Server _server;

    Dictionary<UnitType, UnitData> _dictOfUnits;
    Dictionary<string, UnitGroup> _dictUnitGroups;
    Dictionary<string, GameObject> _dictUnitObjects;

    public List<UnitGroup> PlayUnitGroups { get; private set; }

    public GroupPosition GroupPosition { get; private set; }

    public GameplaySystem GS { get { return _gameplaySystem; } }
    public Dictionary<string, Group> DictGroupPrep { get; private set; }

    public GroupPositioningManager GroupPositioningManager { get; private set; }
    public GroupPositioning GroupPositioning { get; private set; }


    public Action<GameplayState> SwitchState;
    public Action<Group, string> OnAssignGroup;
    public Action OnClientReady;

    private void Awake()
    {
        InstanceHandler.RegisterInstance(this);
    }

    [ServerRpc]
    public void SendCommandToServer(IActionCommand command, RPCInfo info = default)
    {
        if (command == null)
            return;

        command.PlayerID = info.sender;

        _server.HandleCommand(command);
    }

    public void StoreDataOnClient(Dictionary<UnitType, UnitData> dictUnits, GameplaySystem gs)
    {
        _dictOfUnits = dictUnits;
        _gameplaySystem = gs;
        PlayUnitGroups = new();
    }

    [TargetRpc]
    public void SetupClient(PlayerID playerID, Dictionary<string, Group> groups, GroupPosition groupPosition)
    {
        if (!isHost)
            GroupPositioningManager = InstanceHandler.GetInstance<GroupPositioningManager>();

        _dictUnitGroups = new();
        _dictUnitObjects = new();

        DictGroupPrep = groups;
        GroupPosition = groupPosition;
        GroupPositioning = GroupPositioningManager.GetGroupPositioning(groupPosition);
    }

    public void SetupServer(GameplaySystem gameplaySystem, Server server)
    {
        _gameplaySystem = gameplaySystem;
        _server = server;
        GroupPositioningManager = InstanceHandler.GetInstance<GroupPositioningManager>();
    }

    [TargetRpc]
    public void SwitchPlayerState(PlayerID playerID, GameplayState state)
    {
        SwitchState?.Invoke(state);
    }

    [TargetRpc]
    public void SetUnitGroup(PlayerID playerID, List<string> guids)
    {
        PlayUnitGroups.Clear();

        foreach (string guid in guids)
        {
            PlayUnitGroups.Add(_dictUnitGroups[guid]);
        }
    }

    public UnitGroup GetUnitGroup(string guid)
    {
        return _dictUnitGroups[guid];
    }

    public GameObject GetUnitPrefab(UnitType type)
    {
        return _dictOfUnits[type].CombatPrefab;
    }

    public UnitData GetUnitData(UnitType type)
    {
        return _dictOfUnits[type];
    }

    public void AddUnitObject(string guid, GameObject unit)
    {
        _dictUnitObjects.Add(guid, unit);
    }

    public void SetUnitGroup(string guid, UnitGroup group)
    {
        if (_dictUnitGroups.ContainsKey(guid))
        {
            _dictUnitGroups[guid] = group;
            return;
        }

        _dictUnitGroups.Add(guid, group);
    }

    public CombatGroup GetUnitObject(string guid)
    {
        return _dictUnitObjects[guid].GetComponent<CombatGroup>();
    }
}
