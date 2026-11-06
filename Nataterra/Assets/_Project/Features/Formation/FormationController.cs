
using System.Collections.Generic;
using UnityEngine;
using Pathfinding;
using System.Linq;

public enum FormationType
{
    Line,
    Column,
    Grid,
    Wedge,
    Circle
}

public class FormationController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float _formationSpeed = 5f;
    [SerializeField] private float _agentSpeed = 5f;

    [Header("Formation")]
    [SerializeField] private FormationType _formationType = FormationType.Grid;

    [Header("Grid Settings")]
    [SerializeField] private int _gridColumns = 3;

    [Header("Circle Settings")]
    [SerializeField] private float _circleRadius = 4f;

    [Header("Rotation")]
    [SerializeField] private float _rotationSpeed = 8f;

    [Header("Spacing")]
    [SerializeField] private float _horizontalSpacing = 2f;
    [SerializeField] private float _depthSpacing = 2f;

    [Header("Cohesion")]
    [SerializeField] private float _cohesionDistance = 1.5f;
    [SerializeField] private float _cohesionResponse = 2f;
    [SerializeField, Range(0f, 1f)]
    private float _minimumCohesionSpeed = 0.3f;

    [Header("Slot Assignment")]
    [SerializeField] private float _reassignmentInterval = 0.5f;
    [SerializeField] private float _reassignmentThreshold = 0.5f;
    [SerializeField] private float _rotationReassignmentAngle = 5f;

    private float _currentCohesion = 1f;
    private float _reassignmentTimer;
    private bool _hasAssignedSlots;

    private Quaternion _lastAssignmentRotation;

    // Temp Testing
    private Vector3 _lastDestination;
    private bool _hasPreviousDestination;

    private AIPath _aiPath;
    private AIDestinationSetter _destinationSetter;
    private List<FormationAgent> _agents = new();

    

    public Vector3 Destination => _aiPath.destination;
    public float Cohesion => _currentCohesion;
    public float AgentSpeed => _agentSpeed;

    public Vector3 Position => transform.position;
    public Quaternion Rotation => transform.rotation;
    public int AgentCount => _agents.Count;

    private void Awake()
    {
        _aiPath = GetComponent<AIPath>();
        _destinationSetter = GetComponent<AIDestinationSetter>();

        _agents = transform.parent
            .GetComponentsInChildren<FormationAgent>()
            .ToList();

        ReachablePathUtility.Configure(_aiPath);

        AssignAgents();

        _currentCohesion = CalculateCohesion();

        UpdateFormationSpeed();
    }

    private void Update()
    {
        UpdateDestination();
        UpdateCohesion();
        UpdateFormationRotation();
    }

    private void UpdateDestination()
    {
        if (_aiPath == null)
            return;

        Vector3 currentDestination = _aiPath.destination;

        if (!_hasPreviousDestination)
        {
            _lastDestination = currentDestination;
            _hasPreviousDestination = true;
            return;
        }

        if (Vector3.Distance(_lastDestination, currentDestination) < 0.1f)
            return;

        _lastDestination = currentDestination;

        TeleportToFurthestAgent(currentDestination);
    }


    #region Cohesion

    private void UpdateCohesion()
    {
        float targetCohesion = CalculateCohesion();

        _currentCohesion = Mathf.MoveTowards(
            _currentCohesion,
            targetCohesion,
            _cohesionResponse * Time.deltaTime
        );

        UpdateFormationSpeed();
    }

    private void UpdateFormationSpeed()
    {
        float speedMultiplier = Mathf.Lerp(
            _minimumCohesionSpeed,
            1f,
            _currentCohesion
        );

        if (_aiPath != null)
            _aiPath.maxSpeed = _formationSpeed * speedMultiplier;
    }

    private float CalculateCohesion()
    {
        if (_agents.Count == 0)
            return 1f;

        int agentsInFormation = 0;
        int validAgents = 0;

        float cohesionDistanceSqr =
            _cohesionDistance * _cohesionDistance;

        foreach (FormationAgent agent in _agents)
        {
            if (agent == null)
                continue;

            validAgents++;

            Vector3 slotPosition = GetAgentTargetPosition(agent);

            Vector3 offset = agent.transform.position - slotPosition;
            offset.y = 0f;

            if (offset.sqrMagnitude <= cohesionDistanceSqr)
                agentsInFormation++;
        }

        if (validAgents == 0)
            return 1f;

        return (float)agentsInFormation / validAgents;
    }

    #endregion

    public Vector3 GetAgentTargetPosition(FormationAgent agent)
    {
        return GetSlotPosition(agent.SlotIndex);
    }

    #region Movement

    public void SetDestination(Vector3 destination)
    {
        if (_aiPath == null)
            return;

        if (_destinationSetter != null)
            _destinationSetter.target = null;

        _aiPath.destination = destination;

        TeleportToFurthestAgent(destination);
    }

    private void TeleportToFurthestAgent(Vector3 destination)
    {
        Vector3 direction = destination - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
            return;

        direction.Normalize();

        FormationAgent furthestAgent = null;
        float furthestDistance = 0f;

        foreach (FormationAgent agent in _agents)
        {
            Vector3 offset = agent.transform.position - transform.position;
            offset.y = 0f;

            float distance = Vector3.Dot(offset, direction);

            if (distance > furthestDistance)
            {
                furthestDistance = distance;
                furthestAgent = agent;
            }
        }

        if (furthestAgent == null)
            return;

        Vector3 teleportPosition = furthestAgent.transform.position;

        _aiPath.Teleport(teleportPosition);

        _lastDestination = destination;
    }

    private void UpdateFormationRotation()
    {
        if (_aiPath.reachedDestination || _aiPath.reachedEndOfPath)
            return;

        Vector3 direction = _aiPath.steeringTarget - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            _rotationSpeed * Time.deltaTime
        );

        UpdateRotationSlotAssignments();
    }

    private void UpdateRotationSlotAssignments()
    {
        if (!_hasAssignedSlots)
            return;

        _reassignmentTimer += Time.deltaTime;

        if (_reassignmentTimer < _reassignmentInterval)
            return;

        _reassignmentTimer = 0f;

        float rotationDifference = Quaternion.Angle(
            _lastAssignmentRotation,
            transform.rotation
        );

        if (rotationDifference < _rotationReassignmentAngle)
            return;

        _lastAssignmentRotation = transform.rotation;

        ReassignSlots(false);
    }

    #endregion

    #region Agent Assignment

    public void AssignAgents()
    {
        _agents.RemoveAll(agent => agent == null);

        _hasAssignedSlots = false;

        ReassignSlots(true);

        _lastAssignmentRotation = transform.rotation;
    }

    private void ReassignSlots(bool force)
    {
        _agents.RemoveAll(agent => agent == null);

        int count = _agents.Count;

        if (count == 0)
            return;

        float[,] costs = new float[count, count];

        for (int agentIndex = 0; agentIndex < count; agentIndex++)
        {
            Vector3 agentPosition = _agents[agentIndex].transform.position;

            for (int slotIndex = 0; slotIndex < count; slotIndex++)
            {
                Vector3 slotPosition = GetSlotPosition(slotIndex);

                costs[agentIndex, slotIndex] = Vector3.Distance(
                    agentPosition,
                    slotPosition
                );
            }
        }

        int[] optimalAssignment = HungarianAlgorithm.Solve(costs);

        float currentCost = 0f;

        bool validCurrentAssignment = _hasAssignedSlots;

        if (validCurrentAssignment)
        {
            for (int i = 0; i < count; i++)
            {
                int slotIndex = _agents[i].SlotIndex;

                if (slotIndex < 0 || slotIndex >= count)
                {
                    validCurrentAssignment = false;
                    break;
                }

                currentCost += costs[i, slotIndex];
            }
        }

        float optimalCost = 0f;

        for (int i = 0; i < count; i++)
        {
            optimalCost += costs[i, optimalAssignment[i]];
        }

        if (!force && validCurrentAssignment)
        {
            float improvement = currentCost - optimalCost;

            if (improvement <= _reassignmentThreshold)
                return;
        }

        for (int i = 0; i < count; i++)
        {
            _agents[i].SetFormation(
                this,
                optimalAssignment[i]
            );
        }

        _hasAssignedSlots = true;
    }

    public void SetFormationType(FormationType formationType)
    {
        _formationType = formationType;

        AssignAgents();
    }

    #endregion

    #region Slot Positions

    public Vector3 GetSlotPosition(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= _agents.Count)
            return transform.position;

        Vector3 localPosition = _formationType switch
        {
            FormationType.Line => GetLinePosition(slotIndex),
            FormationType.Column => GetColumnPosition(slotIndex),
            FormationType.Grid => GetGridPosition(slotIndex),
            FormationType.Wedge => GetWedgePosition(slotIndex),
            FormationType.Circle => GetCirclePosition(slotIndex),
            _ => Vector3.zero
        };

        return transform.TransformPoint(localPosition);
    }

    private Vector3 GetLinePosition(int index)
    {
        float x = (
            index - (_agents.Count - 1) * 0.5f
        ) * _horizontalSpacing;

        return new Vector3(x, 0f, 0f);
    }

    private Vector3 GetColumnPosition(int index)
    {
        return new Vector3(
            0f,
            0f,
            -index * _depthSpacing
        );
    }

    private Vector3 GetGridPosition(int index)
    {
        int columns = Mathf.Max(1, _gridColumns);

        int row = index / columns;
        int column = index % columns;

        int agentsInRow = Mathf.Min(
            columns,
            _agents.Count - row * columns
        );

        float x = (
            column - (agentsInRow - 1) * 0.5f
        ) * _horizontalSpacing;

        float z = -row * _depthSpacing;

        return new Vector3(x, 0f, z);
    }

    private Vector3 GetWedgePosition(int index)
    {
        int row = 0;
        int remainingIndex = index;

        while (remainingIndex >= row + 1)
        {
            remainingIndex -= row + 1;
            row++;
        }

        int agentsInRow = row + 1;

        float x = (
            remainingIndex - (agentsInRow - 1) * 0.5f
        ) * _horizontalSpacing;

        float z = -row * _depthSpacing;

        return new Vector3(x, 0f, z);
    }

    private Vector3 GetCirclePosition(int index)
    {
        if (_agents.Count == 0)
            return Vector3.zero;

        float angle = (
            2f * Mathf.PI * index
        ) / _agents.Count;

        float x = Mathf.Sin(angle) * _circleRadius;
        float z = Mathf.Cos(angle) * _circleRadius;

        return new Vector3(x, 0f, z);
    }

    #endregion
}

public static class HungarianAlgorithm
{
    public static int[] Solve(float[,] costs)
    {
        int count = costs.GetLength(0);

        if (count != costs.GetLength(1))
        {
            throw new System.ArgumentException(
                "Cost matrix must be square."
            );
        }

        float[] u = new float[count + 1];
        float[] v = new float[count + 1];

        int[] p = new int[count + 1];
        int[] way = new int[count + 1];

        for (int i = 1; i <= count; i++)
        {
            p[0] = i;

            int j0 = 0;

            float[] minValues = new float[count + 1];
            bool[] used = new bool[count + 1];

            for (int j = 0; j <= count; j++)
                minValues[j] = float.PositiveInfinity;

            do
            {
                used[j0] = true;

                int i0 = p[j0];
                float delta = float.PositiveInfinity;

                int j1 = 0;

                for (int j = 1; j <= count; j++)
                {
                    if (used[j])
                        continue;

                    float current =
                        costs[i0 - 1, j - 1] - u[i0] - v[j];

                    if (current < minValues[j])
                    {
                        minValues[j] = current;
                        way[j] = j0;
                    }

                    if (minValues[j] < delta)
                    {
                        delta = minValues[j];
                        j1 = j;
                    }
                }

                for (int j = 0; j <= count; j++)
                {
                    if (used[j])
                    {
                        u[p[j]] += delta;
                        v[j] -= delta;
                    }
                    else
                    {
                        minValues[j] -= delta;
                    }
                }

                j0 = j1;

            } while (p[j0] != 0);

            do
            {
                int j1 = way[j0];

                p[j0] = p[j1];

                j0 = j1;

            } while (j0 != 0);
        }

        int[] assignment = new int[count];

        for (int j = 1; j <= count; j++)
        {
            assignment[p[j] - 1] = j - 1;
        }

        return assignment;
    }
}
