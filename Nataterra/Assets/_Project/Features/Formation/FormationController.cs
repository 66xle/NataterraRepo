
using System.Collections.Generic;
using UnityEngine;
using Pathfinding;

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
    private struct AgentPosition
    {
        public FormationAgent Agent;
        public Vector3 LocalPosition;

        public AgentPosition(FormationAgent agent, Vector3 localPosition)
        {
            Agent = agent;
            LocalPosition = localPosition;
        }
    }

    [Header("Movement")]
    [SerializeField] private AIPath _aiPath;
    [SerializeField] private AIDestinationSetter _destinationSetter;
    [SerializeField] private float _formationSpeed = 5f;
    [SerializeField] private float _agentSpeed = 5f;

    [Header("Separation")]
    [SerializeField] private float _separationRadius = 2f;
    [SerializeField] private float _separationStrength = 1f;

    [Header("Agents")]
    [SerializeField] private List<FormationAgent> _agents = new();

    [Header("Formation")]
    [SerializeField] private FormationType _formationType = FormationType.Grid;

    [Header("Spacing")]
    [SerializeField] private float _horizontalSpacing = 2f;
    [SerializeField] private float _depthSpacing = 2f;

    [Header("Grid Settings")]
    [SerializeField] private int _gridColumns = 3;

    [Header("Circle Settings")]
    [SerializeField] private float _circleRadius = 4f;

    [Header("Rotation")]
    [SerializeField] private float _rotationSpeed = 8f;

    [Header("Cohesion")]
    [SerializeField] private float _cohesionDistance = 1.5f;
    [SerializeField] private float _cohesionResponse = 2f;
    [SerializeField, Range(0f, 1f)] private float _minimumCohesionSpeed = 0.3f;

    private float _currentCohesion = 1f;

    public float Cohesion => _currentCohesion;

    public float AgentSpeed => _agentSpeed;
    public Vector3 Position => transform.position;
    public Quaternion Rotation => transform.rotation;
    public int AgentCount => _agents.Count;

    private void Awake()
    {
        AssignAgents();

        _currentCohesion = CalculateCohesion();
        _aiPath.maxSpeed = _formationSpeed * _currentCohesion;
    }

    private void Update()
    {
        UpdateCohesion();
        UpdateFormationRotation();
    }

    private void UpdateCohesion()
    {
        float targetCohesion = CalculateCohesion();

        _currentCohesion = Mathf.MoveTowards(
            _currentCohesion,
            targetCohesion,
            _cohesionResponse * Time.deltaTime
        );

        float speedMultiplier = Mathf.Lerp(
            _minimumCohesionSpeed,
            1f,
            _currentCohesion
        );

        _aiPath.maxSpeed = _formationSpeed * speedMultiplier;
    }

    private float CalculateCohesion()
    {
        if (_agents.Count == 0)
            return 1f;

        int agentsInFormation = 0;
        int validAgents = 0;

        float cohesionDistanceSqr = _cohesionDistance * _cohesionDistance;

        foreach (FormationAgent agent in _agents)
        {
            if (agent == null)
                continue;

            validAgents++;

            Vector3 slotPosition = GetAgentTargetPosition(agent);

            Vector3 offset = agent.transform.position - slotPosition;
            offset.y = 0f;

            if (offset.sqrMagnitude <= cohesionDistanceSqr)
            {
                agentsInFormation++;
            }
        }

        if (validAgents == 0)
            return 1f;

        return (float)agentsInFormation / validAgents;
    }

    public Vector3 GetSeparationOffset(FormationAgent agent)
    {
        Vector3 separation = Vector3.zero;

        foreach (FormationAgent other in _agents)
        {
            if (other == null || other == agent)
                continue;

            Vector3 direction = agent.transform.position - other.transform.position;
            direction.y = 0f;

            float distanceSqr = direction.sqrMagnitude;
            float radiusSqr = _separationRadius * _separationRadius;

            if (distanceSqr >= radiusSqr)
                continue;

            float distance = Mathf.Sqrt(distanceSqr);

            if (distance < 0.001f)
            {
                float angle = agent.SlotIndex * 137.5f;
                direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            }
            else
            {
                direction /= distance;
            }

            float strength = 1f - distance / _separationRadius;

            separation += direction * strength;
        }

        separation = Vector3.ClampMagnitude(separation, 1f);

        return separation * _separationStrength;
    }

    public Vector3 GetAgentTargetPosition(FormationAgent agent)
    {
        Vector3 slotPosition = GetSlotPosition(agent.SlotIndex);
        Vector3 separationOffset = GetSeparationOffset(agent);

        return slotPosition + separationOffset;
    }


    public void SetDestination(Vector3 destination)
    {
        _destinationSetter.target = null;
        _aiPath.destination = destination;
    }

    public void AssignAgents()
    {
        _agents.RemoveAll(agent => agent == null);

        List<AgentPosition> sortedAgents = new List<AgentPosition>();

        foreach (FormationAgent agent in _agents)
        {
            Vector3 localPosition = transform.InverseTransformPoint(agent.transform.position);

            sortedAgents.Add(new AgentPosition(agent, localPosition));
        }

        if (_formationType == FormationType.Circle)
        {
            AssignCircleSlots(sortedAgents);
            return;
        }

        // Sort agents from front to back.
        sortedAgents.Sort((a, b) =>
        {
            return b.LocalPosition.z.CompareTo(a.LocalPosition.z);
        });

        int currentIndex = 0;
        int row = 0;

        while (currentIndex < sortedAgents.Count)
        {
            int rowCapacity = GetRowCapacity(row, sortedAgents.Count);

            int agentsInRow = Mathf.Min(rowCapacity, sortedAgents.Count - currentIndex);

            List<AgentPosition> currentRow = sortedAgents.GetRange(currentIndex, agentsInRow);

            // Sort agents from left to right.
            currentRow.Sort((a, b) =>
            {
                return a.LocalPosition.x.CompareTo(b.LocalPosition.x);
            });

            // Assign slots.
            for (int i = 0; i < currentRow.Count; i++)
            {
                currentRow[i].Agent.SetFormation(this, currentIndex + i);
            }

            currentIndex += agentsInRow;
            row++;
        }
    }

    private int GetRowCapacity(int row, int agentCount)
    {
        switch (_formationType)
        {
            case FormationType.Line:
                return agentCount;

            case FormationType.Column:
                return 1;

            case FormationType.Grid:
                return Mathf.Max(1, _gridColumns);

            case FormationType.Wedge:
                return row + 1;

            default:
                return agentCount;
        }
    }

    private void AssignCircleSlots(List<AgentPosition> agents)
    {
        agents.Sort((a, b) =>
        {
            float angleA = Mathf.Atan2(a.LocalPosition.x, a.LocalPosition.z);
            float angleB = Mathf.Atan2(b.LocalPosition.x, b.LocalPosition.z);

            return angleA.CompareTo(angleB);
        });

        for (int i = 0; i < agents.Count; i++)
        {
            agents[i].Agent.SetFormation(this, i);
        }
    }

    public void SetFormationType(FormationType formationType)
    {
        _formationType = formationType;
        AssignAgents();
    }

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
        float x = (index - (_agents.Count - 1) * 0.5f) * _horizontalSpacing;

        return new Vector3(x, 0f, 0f);
    }

    private Vector3 GetColumnPosition(int index)
    {
        return new Vector3(0f, 0f, -index * _depthSpacing);
    }

    private Vector3 GetGridPosition(int index)
    {
        int columns = Mathf.Max(1, _gridColumns);

        int row = index / columns;
        int column = index % columns;

        int agentsInRow = Mathf.Min(columns, _agents.Count - row * columns);

        float x = (column - (agentsInRow - 1) * 0.5f) * _horizontalSpacing;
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

        float x = (remainingIndex - (agentsInRow - 1) * 0.5f) * _horizontalSpacing;
        float z = -row * _depthSpacing;

        return new Vector3(x, 0f, z);
    }

    private Vector3 GetCirclePosition(int index)
    {
        float angle = (2f * Mathf.PI * index) / _agents.Count;

        float x = Mathf.Sin(angle) * _circleRadius;
        float z = Mathf.Cos(angle) * _circleRadius;

        return new Vector3(x, 0f, z);
    }

    private void UpdateFormationRotation()
    {
        Vector3 direction = _aiPath.velocity;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            _rotationSpeed * Time.deltaTime
        );
    }
}
