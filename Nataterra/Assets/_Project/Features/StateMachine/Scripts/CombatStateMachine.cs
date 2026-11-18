using PurrNet;
using System.Collections.Generic;
using System;
using UnityEngine;

public class CombatStateMachine : NetworkBehaviour
{
    List<Group> _listOfGroups;

    GameplaySystem _gameplaySystem;
    Server _server;

    public GameplaySystem GS { get { return _gameplaySystem; } }
    public List<Group> ListOfGroups { get { return _listOfGroups; } }

    public Action<GameplayState> SwitchState;
    public Action<Group, string> OnAssignGroup;

    private void Awake()
    {
        InstanceHandler.RegisterInstance(this);
    }

    [TargetRpc]
    public void SetupClient(PlayerID playerID, List<Group> groups, GameplaySystem gameplaySystem)
    {
        _listOfGroups = groups;
        _gameplaySystem = gameplaySystem;
    }

    public void SetupServer(GameplaySystem gameplaySystem, Server server)
    {
        _gameplaySystem = gameplaySystem;
        _server = server;
    }

    [ServerRpc]
    public void ClientReady(PlayerID playerID)
    {
        _server.ClientReady(playerID);
    }

    [TargetRpc]
    public void SwitchPlayerState(PlayerID playerID, GameplayState state)
    {
        SwitchState?.Invoke(state);
    }
}
