using PurrNet;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public enum GroupPosition
{
    A,
    B
}

public class GroupPositioningManager : MonoBehaviour
{
    Dictionary<int, Vector3> _groupPositions = new();

    public GroupPositioning GroupA;
    public GroupPositioning GroupB;

    private void Awake()
    {
        GroupPositioning[] gp = GetComponentsInChildren<GroupPositioning>();
        GroupA = gp[0];
        GroupB = gp[1];

        foreach (GroupPositioning group in gp)
        {
            _groupPositions.AddRange(group.Positions);
        }

        InstanceHandler.RegisterInstance(this);
    }

    private void OnDestroy()
    {
        InstanceHandler.UnregisterInstance<GroupPositioningManager>();
    }

    public GroupPositioning GetGroupPositioning(GroupPosition groupPosition)
    {
        return groupPosition == GroupPosition.A ? GroupA : GroupB;
    }
}
