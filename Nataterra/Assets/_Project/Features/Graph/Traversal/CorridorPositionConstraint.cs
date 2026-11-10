using Pathfinding;
using UnityEngine;

public class CorridorPositionConstraint : MonoBehaviour
{
    [Header("Constraint")]
    [SerializeField] private float _correctionRadius = 2f;
    [SerializeField] private float _checkInterval = 0.1f;

    [Header("Movement")]
    [SerializeField] private float _movementThreshold = 0.05f;

    private CorridorTraversal _traversal;
    private float _checkTimer;

    private AIPath _aiPath;
    private Seeker _seeker;

    public void Initialize(CorridorTraversal traversal)
    {
        _traversal = traversal;
        _aiPath = GetComponent<AIPath>();
        _seeker = GetComponent<Seeker>();

        _seeker.preProcessPath += OnPreProcessPath;
    }

    private void OnPreProcessPath(Path path)
    {
        if (_traversal != null)
            path.traversalProvider = _traversal;
    }

    private void OnDestroy()
    {
        if (_traversal != null)
            _seeker.preProcessPath -= OnPreProcessPath;
    }

    private void Update()
    {
        if (_traversal == null)
            return;

        // Only check the position when the agent has stopped moving.
        if (_aiPath.velocity.sqrMagnitude > _movementThreshold * _movementThreshold)
        {
            _checkTimer = 0f;
            return;
        }

        _checkTimer += Time.deltaTime;

        if (_checkTimer < _checkInterval)
            return;

        _checkTimer = 0f;

        CheckPosition();
    }

    private void CheckPosition()
    {
        if (!_traversal.TryGetClosestAllowedNode(
                transform.position,
                _seeker.traversableTags,
                _correctionRadius,
                out GraphNode closestNode))
        {
            return;
        }

        Vector3 correctionPosition = (Vector3)closestNode.position;

        _aiPath.Teleport(correctionPosition, true);
    }
}