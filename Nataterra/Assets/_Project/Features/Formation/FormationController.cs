
using Pathfinding;
using PurrNet;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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
    public bool IsTesting = false;

    [Header("Movement")]
    [SerializeField] private float _formationSpeed = 5f;
    [SerializeField] private float _agentSpeed = 5f;
    [SerializeField] private float _nearDestination = 2f;
    [SerializeField] private float _slotSmoothTime = 0.25f;
    [SerializeField] private float _linkDistance = 1f;


    [Header("Agent Speed")]
    [Tooltip("How far behind the average position of the other units an agent must be to reach maximum catch-up speed.")]
    [SerializeField] private float _catchUpDistance = 2f;
    [SerializeField] private float _maximumSpeedMultiplier = 2f;

    [Tooltip("How quickly an agent accelerates or decelerates towards its calculated target speed. Higher values make speed changes happen faster.")]
    [SerializeField] private float _speedResponse = 3f;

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

    [Header("Formation")]
    [SerializeField] private FormationType _formationType = FormationType.Grid;

    [Header("Grid Settings")]
    [SerializeField] private int _gridColumns = 3;

    [Header("Circle Settings")]
    [SerializeField] private float _circleRadius = 4f;

    [Header("Rotation")]
    [SerializeField] private float _rotationSpeed = 8f;

    


    private string _guid;
    
    private float _currentCohesion = 1f;
    private float _reassignmentTimer;
    private bool _hasAssignedSlots;
    private int _lastAgentCount;

    private PlayerID _playerID;
    private FormationController _formationToMerge;
    private bool _isNearDestination;

    private Quaternion _lastAssignmentRotation;

    private int _currentCellIndex;
    private int _destinationCellIndex;
    private UnitType? _unitType = null;

    // Temp for testing (GraphTesting Scene)
    private Vector3 _lastDestination;
    private bool _hasPreviousDestination;

    private bool _isLinkOnPath;

    private AIPath _aiPath;
    private CorridorPositionConstraint _constraint;
    private Seeker _seeker;
    [HideInInspector] public List<FormationAgent> Agents = new();

    public Action<PlayerID, FormationController, FormationController> OnNearDestination;

    public float LinkDistance => _linkDistance;
    public float SlotSmoothTime => _slotSmoothTime;
    public FormationController FormationToMerge => _formationToMerge;
    public int CellIndex => _currentCellIndex;
    public int DestinationCellIndex => _destinationCellIndex;
    public UnitType Type => _unitType.Value;
    public string GUID => _guid;

    public Vector3 Destination => _aiPath.destination;
    public float Cohesion => _currentCohesion;
    public float AgentSpeed => _agentSpeed;
    public float SpeedResponse => _speedResponse;

    public Vector3 Position => transform.position;
    public Quaternion Rotation => transform.rotation;
    public int AgentCount => Agents.Count;

    private void Awake()
    {
        if (!IsTesting)
            return;

        _aiPath = GetComponent<AIPath>();
        _constraint = GetComponent<CorridorPositionConstraint>();
        _seeker = GetComponent<Seeker>();

        Agents = transform.parent.GetComponentsInChildren<FormationAgent>().ToList();

        foreach (var item in Agents)
        {
            item.Init(this);
        }

        AssignAgents();
    }

    private void Update()
    {
        UpdateDestination();
        UpdateCohesion();
        UpdateFormationRotation();
        UpdateAgents();
        IsNearDestination();

        CheckNodeLink();
    }


    public void Init(PlayerID playerID, string guid, int cellIndex, UnitType type)
    {
        _playerID = playerID;
        _guid = guid;
        Agents = new();
        _currentCellIndex = cellIndex;
        _unitType = type;

        _isNearDestination = true;
        _aiPath = GetComponent<AIPath>();
        _constraint = GetComponent<CorridorPositionConstraint>();
        _seeker = GetComponent<Seeker>();
    }

    public void SetTraversal(CorridorTraversal traversal)
    {
        _constraint.Initialize(traversal);
    }

    public void SetDestinationIndex(int destination)
    {
        _destinationCellIndex = destination;
    }

    public void SetCellIndex(int cellIndex)
    {
        _currentCellIndex = cellIndex;
    }

    public void AddAgent(FormationAgent agent)
    {
        Agents.Add(agent);
    }

    public void RemoveAgent(FormationAgent agent)
    {
        Agents.Remove(agent);
    }

    public void SetFormationToMerge(FormationController controller)
    {
        _formationToMerge = controller;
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

    private void CheckNodeLink()
    {
        if (!_isLinkOnPath)
            return;

        Path path = _seeker.GetCurrentPath();
        if (_aiPath.pathPending || path == null || path.path == null)
            return;

        for (int i = 0; i < path.path.Count; i++)
        {
            GraphNode node = path.path[i];
            NodeLink2 link = NodeLink2.GetNodeLink(node);

            if (link != null)
            {
                Vector3 startLinkPos = (Vector3)node.position;
                Vector3 endLinkPos = (Vector3)path.path[i + 1].position;

                float distance = Vector3.Distance(transform.position, startLinkPos);
                if (distance <= _linkDistance)
                {
                    Debug.Log($"Link is near");

                    _isLinkOnPath = false;

                    _aiPath.Teleport(endLinkPos);

                    // set agents target slot to link position
                    foreach (FormationAgent agent in Agents)
                    {
                        agent.SetLinkPosition(startLinkPos, endLinkPos);
                        Debug.Log(startLinkPos);
                    }
                }

                return;
            }
        }

        _isLinkOnPath = false;
    }


    public float GetAgentSpeed(FormationAgent agent)
    {
        if (Agents.Count <= 1)
            return _agentSpeed;

        Vector3 agentPosition = agent.transform.position;
        Vector3 formationForward = transform.forward;

        // Determine how far behind the formation the agent is.
        float agentProgress = Vector3.Dot(
            agentPosition - transform.position,
            formationForward
        );

        // Find the average progress of all other agents.
        float totalProgress = 0f;
        int count = 0;

        foreach (FormationAgent other in Agents)
        {
            if (other == null || other == agent)
                continue;

            float progress = Vector3.Dot(
                other.transform.position - transform.position,
                formationForward
            );

            totalProgress += progress;
            count++;
        }

        if (count == 0)
            return _agentSpeed;

        float averageProgress = totalProgress / count;

        // Only boost agents that are falling behind their group.
        float distanceBehind = averageProgress - agentProgress;

        float catchUp = Mathf.Clamp01(
            distanceBehind / _catchUpDistance
        );

        float speedMultiplier = Mathf.Lerp(
            1f,
            _maximumSpeedMultiplier,
            catchUp
        );

        return _agentSpeed * speedMultiplier;
    }

    #region Cohesion

    private void UpdateCohesion()
    {
        float targetCohesion = CalculateCohesion();

        _currentCohesion = Mathf.MoveTowards(_currentCohesion, targetCohesion, _cohesionResponse * Time.deltaTime);

        UpdateFormationSpeed();
    }

    private void UpdateFormationSpeed()
    {
        float speedMultiplier = Mathf.Lerp(_minimumCohesionSpeed, 1f, _currentCohesion);

        if (_aiPath != null)
            _aiPath.maxSpeed = _formationSpeed * speedMultiplier;
    }

    private float CalculateCohesion()
    {
        if (Agents.Count == 0)
            return 1f;

        int agentsInFormation = 0;
        int validAgents = 0;

        float cohesionDistanceSqr =
            _cohesionDistance * _cohesionDistance;

        foreach (FormationAgent agent in Agents)
        {
            if (agent == null)
                continue;

            validAgents++;

            Vector3 slotPosition = agent.CurrentSlotPos;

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

    #region Movement

    public void SetDestination(Vector3 destination)
    {
        if (_aiPath == null)
            return;

        _isNearDestination = false;

        _aiPath.destination = destination;
        _aiPath.SearchPath();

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

        foreach (FormationAgent agent in Agents)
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

        _seeker.pathCallback += OnTeleportPathComplete;
        _aiPath.SearchPath();
    }

    private void OnTeleportPathComplete(Path path)
    {
        _seeker.pathCallback -= OnTeleportPathComplete;

        if (path.error || path.vectorPath == null || path.vectorPath.Count < 2)
            return;

        Vector3 nextWaypoint = path.vectorPath[1];

        Vector3 direction = nextWaypoint - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }

        _isLinkOnPath = true;
        CheckNodeLink();
        ReassignSlots(true);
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

        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, _rotationSpeed * Time.deltaTime);
    }

    private void IsNearDestination()
    {
        if (_formationToMerge == null)
            return;

        if (_aiPath.remainingDistance <= _nearDestination && !_isNearDestination)
        {
            OnNearDestination?.Invoke(_playerID, this, _formationToMerge);

            _isNearDestination = true;
            _formationToMerge = null;
        }
    }

    #endregion

    #region Agent Assignment

    private void UpdateAgents()
    {
        if (_lastAgentCount != AgentCount)
        {
            AssignAgents();
        }
    }

    public void AssignAgents()
    {
        _lastAgentCount = AgentCount;

        Agents.RemoveAll(agent => agent == null);

        _hasAssignedSlots = false;

        ReassignSlots(true);

        _lastAssignmentRotation = transform.rotation;
    }


    private void ReassignSlots(bool force)
    {
        Agents.RemoveAll(agent => agent == null);

        int count = Agents.Count;

        if (count == 0)
            return;

        float[,] costs = new float[count, count];

        // Calculate agent-to-slot distances.
        for (int agentIndex = 0; agentIndex < count; agentIndex++)
        {
            Vector3 agentPosition = Agents[agentIndex].transform.position;

            for (int slotIndex = 0; slotIndex < count; slotIndex++)
            {
                Vector3 slotPosition = GetSlotPosition(slotIndex);

                costs[agentIndex, slotIndex] = Vector3.Distance(
                    agentPosition,
                    slotPosition
                );
            }
        }

        int[] assignment = new int[count];

        if (_formationType == FormationType.Grid)
        {
            // Sort agents from left to right.
            List<int> sortedAgents = new();

            for (int i = 0; i < count; i++)
                sortedAgents.Add(i);

            sortedAgents.Sort((a, b) =>
            {
                Vector3 posA = transform.InverseTransformPoint(
                    Agents[a].transform.position
                );

                Vector3 posB = transform.InverseTransformPoint(
                    Agents[b].transform.position
                );

                return posA.x.CompareTo(posB.x);
            });

            int columns = Mathf.Max(1, _gridColumns);
            int agentOffset = 0;

            // Assign agents column by column.
            for (int column = 0; column < Mathf.Min(columns, count); column++)
            {
                List<int> columnAgents = new();
                List<int> columnSlots = new();

                // Collect slots belonging to this column.
                for (int slot = column; slot < count; slot += columns)
                    columnSlots.Add(slot);

                // Take the corresponding number of agents.
                for (int i = 0; i < columnSlots.Count; i++)
                {
                    columnAgents.Add(sortedAgents[agentOffset]);
                    agentOffset++;
                }

                // Sort agents front to back within this column.
                columnAgents.Sort((a, b) =>
                {
                    Vector3 posA = transform.InverseTransformPoint(
                        Agents[a].transform.position
                    );

                    Vector3 posB = transform.InverseTransformPoint(
                        Agents[b].transform.position
                    );

                    return posA.z.CompareTo(posB.z);
                });

                // Sort slots front to back.
                columnSlots.Sort((a, b) =>
                {
                    Vector3 posA = transform.InverseTransformPoint(
                        GetSlotPosition(a)
                    );

                    Vector3 posB = transform.InverseTransformPoint(
                        GetSlotPosition(b)
                    );

                    return posA.z.CompareTo(posB.z);
                });

                // Pair agents with their corresponding slots.
                for (int i = 0; i < columnAgents.Count; i++)
                {
                    assignment[columnAgents[i]] = columnSlots[i];
                }
            }
        }
        else
        {
            // Retain Hungarian assignment for other formation types.
            assignment = HungarianAlgorithm.Solve(costs);
        }

        // Calculate current assignment cost.
        float currentCost = 0f;
        bool validCurrentAssignment = _hasAssignedSlots;

        if (validCurrentAssignment)
        {
            for (int i = 0; i < count; i++)
            {
                int slotIndex = Agents[i].SlotIndex;

                if (slotIndex < 0 || slotIndex >= count)
                {
                    validCurrentAssignment = false;
                    break;
                }

                currentCost += costs[i, slotIndex];
            }
        }

        // Calculate new assignment cost.
        float newCost = 0f;

        for (int i = 0; i < count; i++)
            newCost += costs[i, assignment[i]];

        // Avoid unnecessary reassignment.
        if (!force && validCurrentAssignment)
        {
            float improvement = currentCost - newCost;

            if (improvement <= _reassignmentThreshold)
                return;
        }

        // Apply assignments.
        for (int i = 0; i < count; i++)
        {
            Agents[i].SetFormation(this, assignment[i]);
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
        if (slotIndex < 0 || slotIndex >= Agents.Count)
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
            index - (Agents.Count - 1) * 0.5f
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
            Agents.Count - row * columns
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
        if (Agents.Count == 0)
            return Vector3.zero;

        float angle = (
            2f * Mathf.PI * index
        ) / Agents.Count;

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
