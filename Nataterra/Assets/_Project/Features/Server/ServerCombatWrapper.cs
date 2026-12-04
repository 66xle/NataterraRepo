using PurrNet;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ServerCombatWrapper 
{
    Dictionary<(PlayerID, string), Group> _dictGroup; 
    Dictionary<PlayerID, List<string>> _dictPlayerGroup; 
    Dictionary<PlayerID, GroupPositioning> _dictGroupPositioning; 

    Dictionary<UnitType, UnitData> _dictUnitData;
    Dictionary<PlayerID, bool> _clientReady;
    List<PlayerID> _queue;

    Dictionary<Base, PlayerID> _dictFaction;

    Queue<UnitGroup> _groupInitiative;

    Dictionary<Base, List<Essence>> _dictFactionEssence;
    Dictionary<Biome, List<BiomeData>> _dictBiomeData;

    public Biome Biome { get; private set; }
    public PlayerID GetCurrentPlayer { get { return _queue[0]; } }

    public ServerCombatWrapper(Dictionary<UnitType, UnitData> dictUnitData, Dictionary<Base, List<Essence>> dictFactionEssence, Dictionary<Biome, List<BiomeData>> dictBiomeData)
    {
        _dictUnitData = dictUnitData;
        _dictFactionEssence = dictFactionEssence;
        _dictBiomeData = dictBiomeData;

        _clientReady = new();
        _queue = new();
        _groupInitiative = new();

        _dictFaction = new();
        _dictGroup = new();
        _dictPlayerGroup = new();
        _dictGroupPositioning = new();
    }

    public void SetupClient(PlayerID playerID)
    {
        _clientReady.Add(playerID, false);
        _queue.Add(playerID);
    }

    public void SetPlayerReady(PlayerID playerID, Dictionary<string, Group> dictGroup)
    {
        _clientReady[playerID] = true;

        _dictPlayerGroup.Add(playerID, new());
        foreach(string guid in dictGroup.Keys)
        {
            _dictPlayerGroup[playerID].Add(guid);
        }
    }

    public void GetPlayerGroups(out List<Group> groupA, out List<Group> groupB)
    {
        groupA = new();
        groupB = new();

        List<PlayerID> ids = _dictPlayerGroup.Keys.ToList();
        PlayerID playerA = ids[0];
        PlayerID playerB = ids[0];
        //PlayerID playerB = ids[1];

        foreach (string guid in _dictPlayerGroup[playerA])
        {
            groupA.Add(_dictGroup[(playerA, guid)]);
        }

        foreach (string guid in _dictPlayerGroup[playerB])
        {
            groupB.Add(_dictGroup[(playerB, guid)]);
        }
    }

    public void GetPlayerGroupData(out List<GroupData> groupDataA, out List<GroupData> groupDataB)
    {
        List<PlayerID> ids = _dictPlayerGroup.Keys.ToList();
        PlayerID playerA = ids[0];
        PlayerID playerB = ids[0];

        DetermineMeleeRangedGroups(playerA, out List<Group> meleeA, out List<Group> rangedA);
        DetermineMeleeRangedGroups(playerB, out List<Group> meleeB, out List<Group> rangedB);

        groupDataA = CreateGroupData(playerA, meleeA, rangedA);
        groupDataB = CreateGroupData(playerB, meleeB, rangedB);
    }

    void DetermineMeleeRangedGroups(PlayerID playerID, out List<Group> melee, out List<Group> ranged)
    {
        melee = new();
        ranged = new();

        foreach (string guid in _dictPlayerGroup[playerID])
        {
            Group group = _dictGroup[(playerID, guid)];
            if (group.IsMelee)
            {
                melee.Add(group);
                continue;
            }

            ranged.Add(group);
        }
    }

    List<GroupData> CreateGroupData(PlayerID playerID, List<Group> melee, List<Group> ranged)
    {
        GroupPositioning groupPositioning = _dictGroupPositioning[playerID];

        List<Vector3> meleePositons = groupPositioning.GenerateRow(melee.Count, false);
        List<Vector3> rangedPositions = groupPositioning.GenerateRow(ranged.Count, true);

        List<GroupData> groupData = new List<GroupData>();
        for (int i = 0; i < melee.Count; i++)
        {
            groupData.Add(new(playerID, melee[i].GUID, melee[i].ListOfUnits.Count(), melee[i].GroupType, meleePositons[i]));
        }

        for (int i = 0; i < ranged.Count; i++)
        {
            groupData.Add(new(playerID, ranged[i].GUID, ranged[i].ListOfUnits.Count(), ranged[i].GroupType, rangedPositions[i]));
        }

        return groupData;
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

    public void StorePlayerUnits(PlayerID playerID, Dictionary<string, Group> dictGroups)
    {
        foreach (string guid in dictGroups.Keys)
        {
            _dictGroup.Add((playerID, guid), dictGroups[guid]);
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



    public void StoreGroupInitiative(List<Group> groups)
    {
        _groupInitiative.Clear();

        foreach (Group group in groups)
        {
            Base faction = BaseHelper.GetUnitFaction(group.GroupType);
            UnitGroup unitGroup = new(_dictFaction[faction], group);
            _groupInitiative.Enqueue(unitGroup);
        }
    }

    public UnitGroup GetNextGroupInitiative()
    {
        UnitGroup group = _groupInitiative.Dequeue();
        _groupInitiative.Enqueue(group);

        return group;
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
}
