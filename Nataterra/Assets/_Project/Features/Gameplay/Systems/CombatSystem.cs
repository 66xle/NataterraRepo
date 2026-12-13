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

        UnitData unitData = _gs.CSM.GetUnitData(data.UnitType);

        CombatGroup group = newUnit.GetComponent<CombatGroup>();
        group.SetData(data.PlayerID, unitData.Health, unitData.Armour, unitData.Attack, data.GUID, data.UnitAmount, unitData.IsMelee);
        
        _gs.CSM.AddUnitObject(data.GUID, newUnit);
    }
}
