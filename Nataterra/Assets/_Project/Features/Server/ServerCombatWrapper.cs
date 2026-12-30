using PurrNet;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor.Experimental.GraphView;
using UnityEditor.ShaderGraph;
using UnityEngine;
using static PurrNet.Modules.HierarchyV2;

public struct UnitGroupChange
{
    public string GUID;
    public UnitGroup Group;
}

public class ServerCombatWrapper 
{
    Dictionary<string, UnitGroup> _dictUnitGroup;
    Dictionary<PlayerID, List<GroupData>> _dictGroupData; 
    Dictionary<PlayerID, GroupPositioning> _dictGroupPositioning; 

    Dictionary<UnitType, UnitData> _dictUnitData;
    Dictionary<PlayerID, bool> _clientReady;
    Dictionary<PlayerID, bool> _endRoundReady;

    Dictionary<Base, PlayerID> _dictFaction;

    Queue<UnitGroup> _groupInitiative;
    Queue<UnitGroup> _groupInitiativeActed;

    Dictionary<Base, List<Essence>> _dictFactionEssence;
    Dictionary<Biome, List<BiomeData>> _dictBiomeData;

    List<UnitGroupChange> _listGroupChanges;

    public Biome Biome { get; private set; }

    public ServerCombatWrapper(Dictionary<UnitType, UnitData> dictUnitData, Dictionary<Base, List<Essence>> dictFactionEssence, Dictionary<Biome, List<BiomeData>> dictBiomeData)
    {
        _dictUnitData = dictUnitData;
        _dictFactionEssence = dictFactionEssence;
        _dictBiomeData = dictBiomeData;

        _clientReady = new();
        _endRoundReady = new();
        _groupInitiative = new();
        _groupInitiativeActed = new();

        _dictUnitGroup = new();
        _dictFaction = new();
        _dictGroupData = new();
        _dictGroupPositioning = new();
        _listGroupChanges = new();
    }

    public void SetupClient(PlayerID playerID)
    {
        _clientReady.Add(playerID, false);
    }

    public void SetPlayerReady(PlayerID playerID, List<string> melee, List<string> ranged)
    {
        _clientReady[playerID] = true;

        _dictGroupData.Add(playerID, CreateGroupData(playerID, melee, ranged));
    }

    public bool IsAllPlayersReady()
    {
        foreach (bool value in _clientReady.Values)
        {
            if (!value) return false;
        }

        return true;
    }

    public void SetPlayerEndRound(PlayerID playerID, bool isContinue)
    {
        if (_endRoundReady.ContainsKey(playerID))
        {
            Debug.LogError("SetPlayerEndRound: Already contains player key");
            return;
        }

        _endRoundReady.Add(playerID, isContinue);
    }

    public void GetPlayerEndRoundIsContinue(out bool continueA, out bool continueB)
    {
        GetPlayerIDs(out PlayerID playerA, out PlayerID playerB);

        continueA = _endRoundReady[playerA];
        continueB = _endRoundReady[playerB];
    }

    public bool HasAllPlayersEndRound()
    {
        return _dictGroupData.Count == _endRoundReady.Count;
    }

    public void ResetEndRound()
    {
        _endRoundReady.Clear();
    }


    public void GetPlayerIDs(out PlayerID playerA, out PlayerID playerB)
    {
        List<PlayerID> ids = _dictGroupData.Keys.ToList();
        playerA = ids[0];
        playerB = ids[1];
    }

    public void GetPlayerGroups(out List<UnitGroup> groupA, out List<UnitGroup> groupB)
    {
        groupA = new();
        groupB = new();

        GetPlayerIDs(out PlayerID playerA, out PlayerID playerB);

        foreach (GroupData data in _dictGroupData[playerA])
        {
            groupA.Add(_dictUnitGroup[data.GUID]);
        }

        foreach (GroupData data in _dictGroupData[playerB])
        {
            groupB.Add(_dictUnitGroup[data.GUID]);
        }
    }

    public void GetPlayerGroupData(out List<GroupData> groupDataA, out List<GroupData> groupDataB)
    {
        GetPlayerIDs(out PlayerID playerA, out PlayerID playerB);

        groupDataA = _dictGroupData[playerA];
        groupDataB = _dictGroupData[playerB];
    }

    List<GroupData> CreateGroupData(PlayerID playerID, List<string> melee, List<string> ranged)
    {
        GroupPositioning groupPositioning = _dictGroupPositioning[playerID];

        List<Vector3> meleePositons = groupPositioning.GenerateRow(melee.Count, false);
        List<Vector3> rangedPositions = groupPositioning.GenerateRow(ranged.Count, true);

        List<GroupData> groupData = new List<GroupData>();
        for (int i = 0; i < melee.Count; i++)
        {
            UnitGroup meleeGroup = _dictUnitGroup[melee[i]];
            groupData.Add(new(playerID, meleeGroup.GUID, meleeGroup.UnitCount, meleeGroup.GroupType, meleePositons[i], true));
        }

        for (int i = 0; i < ranged.Count; i++)
        {
            UnitGroup rangedGroup = _dictUnitGroup[ranged[i]];
            groupData.Add(new(playerID, rangedGroup.GUID, rangedGroup.UnitCount, rangedGroup.GroupType, rangedPositions[i], false));
        }

        return groupData;
    }


    public GameObject GetUnitPrefab(UnitType type)
    {
        return _dictUnitData[type].CombatPrefab;
    }

    public void StorePlayerGroups(PlayerID playerID, Dictionary<string, Group> dictGroups)
    {
        foreach (string guid in dictGroups.Keys)
        {
            UnitGroup group = new UnitGroup(playerID, dictGroups[guid]);
            _dictUnitGroup.Add(guid, group);
            AddUnitGroupChange(guid, group);
        }
    }

    public void StorePlayerGroupPosition(PlayerID playerID, GroupPositioningManager manager, GroupPosition groupPosition)
    {
        _dictGroupPositioning.Add(playerID, manager.GetGroupPositioning(groupPosition));
    }


    public void StorePlayerFaction(PlayerID playerID, Base faction)
    {
        _dictFaction.Add(faction, playerID);
    }

    public void StoreGroupInitiative(List<UnitGroup> groups)
    {
        _groupInitiative.Clear();

        foreach (UnitGroup group in groups)
        {
            _groupInitiative.Enqueue(group);
        }
    }

    public UnitGroup GetNextGroupInitiative()
    {
        UnitGroup group = _groupInitiative.Dequeue();
        _groupInitiativeActed.Enqueue(group);

        return group;
    }

    public void ResetGroupInitiative()
    {
        _groupInitiative = new(_groupInitiativeActed);
        _groupInitiativeActed.Clear();
    }

    public bool IsInitiativeQueueDone()
    {
        return _groupInitiative.Count == 0;
    }


    public void SetBiome(Biome biome)
    {
        Biome = biome;
    }

    public BiomeData DrawBiomeData()
    {
        List<BiomeData> biomeDatas = _dictBiomeData[Biome];
        BiomeData data = biomeDatas[Random.Range(0, biomeDatas.Count - 1)];

        return data;
    }

    public int GetBiomeModifier(BiomeData data, Base faction)
    {
        int count = 0;
        foreach (Essence essence in _dictFactionEssence[faction])
        {
            if (data.Essences.Contains(essence))
            {
                count++;
            }
        }

        return count;
    }


    public void AttackGroup(string attackerGUID, string defenderGUID)
    {
        UnitGroup attacker = _dictUnitGroup[attackerGUID];
        UnitGroup defender = _dictUnitGroup[defenderGUID];

        Debug.Log("Damage: " + attacker.TotalAttack);

        defender.TakeDamage(attacker.TotalAttack);
        attacker.ResetBonusAttack();

        AddUnitGroupChange(attackerGUID, attacker);
        AddUnitGroupChange(defenderGUID, defender);
    }

    public void SupportGroup(string supporterGUID, string targetGUID, bool isAttack)
    {
        UnitGroup supporter = _dictUnitGroup[supporterGUID];
        UnitGroup target = _dictUnitGroup[targetGUID];

        if (isAttack)
        {
            target.GainBonusAttack(supporter.BaseAttack);
            Debug.Log("Bonus Attack: " + supporter.BaseAttack);
        }
        else
        {
            target.GainBonusArmour(supporter.BaseArmour);
            Debug.Log("Bonus Armour: " + supporter.BaseArmour);
        }
        

        AddUnitGroupChange(targetGUID, target);
    }

    void AddUnitGroupChange(string guid, UnitGroup group)
    {
        _listGroupChanges.Add(new UnitGroupChange
        {
            GUID = guid,
            Group = group
        });
    }

    public List<UnitGroupChange> GetUnitGroupChanges()
    {
        List<UnitGroupChange> changes = new(_listGroupChanges);
        _listGroupChanges.Clear();
        return changes;
    }
}
