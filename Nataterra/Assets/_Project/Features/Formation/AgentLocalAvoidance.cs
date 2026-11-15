
using System.Collections.Generic;
using Pathfinding;
using UnityEngine;

[RequireComponent(typeof(AIPath))]
public class AgentLocalAvoidance : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] LayerMask AgentLayers;
    [SerializeField] float NeighbourDistance = 2f;

    [Header("Separation")]
    [SerializeField] float AgentRadius = 0.5f;
    [SerializeField] float ExtraSpacing = 0.2f;
    [SerializeField] float MaxAvoidanceSpeed = 2f;

    [Header("Debug")]
    [SerializeField] bool DrawGizmos = true;

    AIPath _aiPath;

    readonly Collider[] _colliderBuffer = new Collider[64];
    readonly List<AgentLocalAvoidance> _neighbours = new List<AgentLocalAvoidance>();

    bool _originalCanMove;
    bool _useFixedUpdate;

    public float Radius => AgentRadius;

    void Awake()
    {
        _aiPath = GetComponent<AIPath>();
        _originalCanMove = _aiPath.canMove;

        _useFixedUpdate = GetComponent<Rigidbody>() != null || GetComponent<Rigidbody2D>() != null;
    }

    void OnEnable()
    {
        if (_aiPath != null)
            _aiPath.canMove = false;
    }

    void OnDisable()
    {
        if (_aiPath != null)
            _aiPath.canMove = _originalCanMove;
    }

    void Update()
    {
        if (!_useFixedUpdate)
            UpdateMovement(Time.deltaTime);
    }

    void FixedUpdate()
    {
        if (_useFixedUpdate)
            UpdateMovement(Time.fixedDeltaTime);
    }

    void UpdateMovement(float deltaTime)
    {
        if (deltaTime <= 0f)
            return;

        if (!_aiPath.isStopped && !_aiPath.reachedDestination)
        {
            Vector3 separation = CalculateSeparation();

            if (separation.sqrMagnitude > 0.001f)
                _aiPath.Move(separation * deltaTime);
        }

        _aiPath.MovementUpdate(deltaTime, out Vector3 nextPosition, out Quaternion nextRotation);
        _aiPath.FinalizeMovement(nextPosition, nextRotation);
    }

    Vector3 CalculateSeparation()
    {
        _neighbours.Clear();

        int count = Physics.OverlapSphereNonAlloc(transform.position, NeighbourDistance, _colliderBuffer, AgentLayers, QueryTriggerInteraction.Ignore);

        Vector3 separation = Vector3.zero;
        float totalWeight = 0f;
        int neighbourCount = 0;

        for (int i = 0; i < count; i++)
        {
            Collider otherCollider = _colliderBuffer[i];

            if (otherCollider == null)
                continue;

            AgentLocalAvoidance other = otherCollider.GetComponentInParent<AgentLocalAvoidance>();

            if (other == null || other == this)
                continue;

            if (_neighbours.Contains(other))
                continue;

            _neighbours.Add(other);

            Vector3 offset = transform.position - other.transform.position;
            offset.y = 0f;

            float distance = offset.magnitude;
            float minimumDistance = AgentRadius + other.Radius + ExtraSpacing;

            if (distance >= minimumDistance)
                continue;

            if (distance < 0.001f)
            {
                offset = GetOverlapDirection(other);
                distance = 0f;
            }
            else
            {
                offset /= distance;
            }

            float weight = Mathf.Clamp01(1f - distance / minimumDistance);

            separation += offset * weight;
            totalWeight += weight;
            neighbourCount++;
        }

        if (neighbourCount == 0 || totalWeight <= 0f)
            return Vector3.zero;

        separation /= neighbourCount;

        if (separation.sqrMagnitude < 0.001f)
            return Vector3.zero;

        return separation.normalized * MaxAvoidanceSpeed * Mathf.Clamp01(totalWeight / neighbourCount);
    }

    Vector3 GetOverlapDirection(AgentLocalAvoidance other)
    {
        return GetEntityId() < other.GetEntityId() ? Vector3.right : Vector3.left;
    }

    void OnDrawGizmosSelected()
    {
        if (!DrawGizmos)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, NeighbourDistance);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, AgentRadius);
    }
}
