using Pathfinding;
using PurrNet;
using System.Collections.Generic;
using System.IO;
using TGS;
using UnityEngine;
using UnityEngine.AI;
using VisualPath;

public class UnitSystem : NetworkBehaviour
{
    public AITraversal Traversal;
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
            SpawnUnit(types[i], GUIDs[i], indexs[i]);
        }
    }


    [ObserversRpc]
    public void SpawnUnitToAll(List<UnitType> types, List<string> GUIDs, int cellIndex)
    {
        for (int i = 0; i < types.Count; i++)
        {
            SpawnUnit(types[i], GUIDs[i], cellIndex);
        }
    }
    
    void SpawnUnit(UnitType type, string GUID, int cellIndex)
    {
        Vector3 spawnPosition = _gs.TGS.CellGetPosition(cellIndex);
        GameObject prefab = _gs.MSM.GetUnitPrefab(type);

        GameObject newUnit = Instantiate(prefab, spawnPosition, Quaternion.identity);
        //newUnit.GetComponent<FlockAgent>().SetPosition(spawnPosition);

        _gs.MSM.AddUnitObject(GUID, newUnit);
    }

    //[ObserversRpc]
    //public async void MoveUnit(List<string> GUIDs, List<VisualHex> listHexes, Vector3 start, Vector3 end)
    //{
    //    List<Vector3> path = await _gs.PathSystem.GeneratePath(listHexes, start, end);
    //    if (path == null) return;

    //    List<FlockAgent> agents = new();

    //    foreach (string guid in GUIDs)
    //    {
    //        GameObject moveUnit = _gs.MSM.GetUnitObject(guid);
    //        FlockAgent agent = moveUnit.GetComponent<FlockAgent>();
            
    //        agents.Add(agent);
    //    }

    //    foreach (FlockAgent agent in agents)
    //    {
    //        agent.SetPath(new(path));
    //        agent.SetNeighbours(agents);
    //    }

    //    FlockDebug.Instance.SetPath(new(path));
    //    FlockDebug.Instance.SetAgents(agents);
    //}

    [ObserversRpc]
    public void MoveUnit(List<string> GUIDs, List<Vector3> borderVertices, Vector3 destination)
    {
        List<Seeker> agents = new();

        foreach (string guid in GUIDs)
        {
            GameObject moveUnit = _gs.MSM.GetUnitObject(guid);
            Seeker agent = moveUnit.GetComponent<Seeker>();

            agents.Add(agent);
        }

        Traversal.Initialize(agents, borderVertices);

        foreach (Seeker agent in agents)
        {
            AIPath ai = agent.transform.GetComponent<AIPath>();
            ai.destination = destination;
            ai.SearchPath();
        }

        Debug.Log("Move Unit");
    }

    [ObserversRpc]
    public void DestroyUnitObjects(List<string> guids)
    {
        foreach (string guid in guids)
        {
            GameObject unit = _gs.MSM.GetUnitObject(guid);
            Destroy(unit);
        }
    }
}
