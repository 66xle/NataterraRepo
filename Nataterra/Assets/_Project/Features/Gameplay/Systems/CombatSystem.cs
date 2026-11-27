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
            SpawnUnit(groupData.UnitType, groupData.Position);
        }

        foreach (GroupData groupData in groupDataB)
        {
            SpawnUnit(groupData.UnitType, groupData.Position);
        }
    }

    public void SpawnUnit(UnitType type, Vector3 position)
    {
        GameObject unitPrefab = _gs.CSM.GetUnitPrefab(type);
        GameObject newUnit = Instantiate(unitPrefab, position, Quaternion.identity);
    }
}
