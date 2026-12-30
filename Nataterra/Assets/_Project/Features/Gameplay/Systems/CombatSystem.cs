using System.Collections.Generic;
using PurrNet;
using UnityEngine;

public class CombatSystem : NetworkBehaviour
{
    GameplaySystem _gs;
    private void Awake()
    {
        _gs = GetComponentInParent<GameplaySystem>();
    }

    [ObserversRpc]
    public void SpawnUnitsToAll(List<GroupData> groupDataA, List<GroupData> groupDataB)
    {
        foreach (GroupData groupData in groupDataA)
        {
            SpawnUnit(groupData);
        }

        foreach (GroupData groupData in groupDataB)
        {
            SpawnUnit(groupData);
        }
    }

    public void SpawnUnit(GroupData data)
    {
        GameObject unitPrefab = _gs.CSM.GetUnitPrefab(data.UnitType);
        GameObject newUnit = Instantiate(unitPrefab, data.Position, Quaternion.identity);

        CombatGroup group = newUnit.GetComponent<CombatGroup>();
        group.SetData(data.GUID, data.IsMeleeRow);
        
        _gs.CSM.AddCombatGroup(data.GUID, group);
        _gs.CSM.AddPlayerMeleeGroup(data.PlayerID);
    }
}
