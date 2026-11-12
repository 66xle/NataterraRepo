using PurrNet;
using System;
using System.Collections.Generic;
using UnityEngine;


public class UnitSystem : NetworkBehaviour
{
    public AITraversal Traversal;
    public GameObject FormationPrefab;
    GameplaySystem _gs;


    private void Awake()
    {
        _gs = GetComponentInParent<GameplaySystem>();
    }


    [TargetRpc]
    public void SpawnUnitToClient(PlayerID target, List<UnitType> types, List<string> GUIDs, List<int> indexs)
    {
        for (int i = 0; i < types.Count; i++)
        {
            SpawnUnit(target, types[i], GUIDs[i], indexs[i]);
        }
    }


    [ObserversRpc]
    public void SpawnUnitToAll(PlayerID playerID, List<UnitType> types, List<string> GUIDs, int cellIndex)
    {
        for (int i = 0; i < types.Count; i++)
        {
            SpawnUnit(playerID, types[i], GUIDs[i], cellIndex);
        }
    }
    
    void SpawnUnit(PlayerID playerID, UnitType type, string GUID, int cellIndex)
    {
        Vector3 spawnPosition = _gs.TGS.CellGetPosition(cellIndex);
        GameObject prefab = _gs.MSM.GetUnitPrefab(type);

        GameObject newUnit = Instantiate(prefab, spawnPosition, Quaternion.identity);
        FormationAgent agent = newUnit.GetComponent<FormationAgent>();
        

        _gs.MSM.AddUnitObject(GUID, newUnit);

        if (_gs.MSM.DoesFormationExist(playerID, cellIndex, type))
        {
            FormationController controller = _gs.MSM.GetFormationFromIndexAndType(playerID, cellIndex, type);
            controller.AddAgent(agent);
            agent.Init(controller);

            return;
        }

        FormationController newController = CreateFormation(playerID, cellIndex, type);
        newController.AddAgent(agent);
        newController.transform.position = spawnPosition;
        agent.Init(newController);
    }


    [ObserversRpc]
    public void MoveUnit(PlayerID playerID, List<string> GUIDs, List<UnitType> types, List<Vector3> borderVertices, int start, int end)
    {
        Dictionary<UnitType, int> dictAmountOfUnits = new();
        foreach (UnitType type in types)
        {
            dictAmountOfUnits[type] = dictAmountOfUnits.GetValueOrDefault(type) + 1;
        }

        Dictionary<UnitType, FormationController> dictController = new();
        var startDict = _gs.MSM.GetDictOfUnitTypes(playerID, start);
        var endDict = _gs.MSM.GetDictOfUnitTypes(playerID, end);
        Vector3 destination = _gs.TGS.CellGetPosition(end);
        CorridorTraversal traversal = Traversal.Initialize(borderVertices);

        for (int i = 0; i < GUIDs.Count; i++)
        {
            string guid = GUIDs[i];
            UnitType type = types[i];

            FormationController endController = null;
            if (endDict != null && endDict.ContainsKey(type))
            {
                endController = _gs.MSM.GetFormationFromIndexAndType(playerID, end, type);

                if (endController == null)
                    Debug.LogError($"End Controller does not exist at cell {end}");
            }

            GameObject moveUnit = _gs.MSM.GetUnitObject(guid);
            FormationAgent agent = moveUnit.GetComponent<FormationAgent>();
            agent.SetTraversal(traversal);

            FormationController controller = _gs.MSM.GetFormationFromUnit(playerID, guid);

            // Move the whole formation
            if (dictAmountOfUnits[type] >= startDict[type].ListOfUnits.Count)
            {
                if (dictController.TryAdd(type, controller))
                {
                    if (endController == null)
                        controller.SetDestinationIndex(end);
                    else
                        MergeFormationDestination(controller, destination, endController, end, type);
                }

                continue;
            }

            // Split units from formation
            if (!dictController.TryGetValue(type, out FormationController newController))
            {
                newController = CreateFormation(playerID, -1, type);

                if (endController == null)
                    newController.SetDestinationIndex(end);
                else
                    MergeFormationDestination(newController, destination, endController, end, type);

                dictController.Add(type, newController);
            }

            controller.RemoveAgent(agent);
            newController.AddAgent(agent);

            if (controller.AgentCount == 0)
                _gs.MSM.RemoveFormation(playerID, controller);
        }

        foreach (var formation in dictController.Values)
        {
            formation.AssignAgents();
            formation.SetTraversal(traversal);
            formation.SetDestination(destination);

            if (formation.FormationToMerge == null)
            {
                _gs.MSM.RemoveFormation(playerID, formation);
                _gs.MSM.AddFormation(playerID, formation, formation.DestinationCellIndex);

                formation.SetCellIndex(formation.DestinationCellIndex);

                continue;
            }
        }

        Debug.Log("Move Unit");
    }

    private void MergeFormationDestination(FormationController controller, Vector3 destination, FormationController endController, int end, UnitType type)
    {
        controller.SetFormationToMerge(endController);
        controller.OnNearDestination += MergeFormation;
    }

    private FormationController CreateFormation(PlayerID playerID, int cellIndex, UnitType type)
    {
        GameObject formationObj = Instantiate(FormationPrefab);
        FormationController newController = formationObj.GetComponent<FormationController>();

        string guid = Guid.NewGuid().ToString();
        newController.Init(playerID, guid, cellIndex, type);

        if (cellIndex != -1)
            _gs.MSM.AddFormation(playerID, newController, cellIndex);

        return newController;
    }

    private void MergeFormation(PlayerID playerID, FormationController moving, FormationController standby)
    {
        _gs.MSM.RemoveFormation(playerID, moving);
        standby.Agents.AddRange(moving.Agents);

        Destroy(moving.gameObject);
    }

    [ObserversRpc]
    public void DestroyUnitObjects(PlayerID playerID, List<string> guids)
    {
        foreach (string guid in guids)
        {
            GameObject unit = _gs.MSM.GetUnitObject(guid);
            FormationAgent agent = unit.GetComponent<FormationAgent>();

            FormationController controller = _gs.MSM.GetFormationFromUnit(playerID, guid);
            controller.RemoveAgent(agent);

            if (controller.AgentCount == 0)
                _gs.MSM.RemoveFormation(playerID, controller);

            Destroy(unit);
        }
    }
}
