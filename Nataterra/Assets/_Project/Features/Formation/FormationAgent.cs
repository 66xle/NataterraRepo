
using UnityEngine;
using Pathfinding;

public class FormationAgent : MonoBehaviour
{
    private Vector3 _currentSlotPos;
    private Vector3 _targetSlotPos;
    private Vector3 _slotVelocity;
    private bool _hasSlotPosition;

    public Vector3 CurrentSlotPos => _currentSlotPos;
    public Vector3 TargetSlotPos => _targetSlotPos;

    private FormationController _formation;
    private AIDestinationSetter _destinationSetter;
    private AIPath _aiPath;
    private CorridorPositionConstraint _constraint;

    private int _slotIndex;
    private Transform _slotTarget;

    private float _currentSpeed;

    public int SlotIndex => _slotIndex;
    public FormationController Formation => _formation;

    private void Update()
    {
        if (_formation == null || _aiPath == null)
            return;

        _targetSlotPos = _formation.GetSlotPosition(SlotIndex);
        _currentSlotPos = Vector3.SmoothDamp(_currentSlotPos, _targetSlotPos, ref _slotVelocity, Formation.SlotSmoothTime);

        float targetSpeed = _formation.GetAgentSpeed(this);
        _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, _formation.SpeedResponse * Time.deltaTime);
        _aiPath.maxSpeed = _currentSpeed;
    }

    private void LateUpdate()
    {
        UpdateSlotPosition();
    }

    public void Init(FormationController controller)
    {
        _aiPath = GetComponent<AIPath>();
        _destinationSetter = GetComponent<AIDestinationSetter>();
        _constraint = GetComponent<CorridorPositionConstraint>();

        _formation = controller;
        _currentSpeed = _formation.AgentSpeed;

        ReachablePathUtility.Configure(_aiPath);

        GameObject target = new GameObject($"{name}_FormationTarget");
        _slotTarget = target.transform;

        if (_destinationSetter != null)
            _destinationSetter.target = _slotTarget;
    }

    public void SetTraversal(CorridorTraversal traversal)
    {
        _constraint.Initialize(traversal);
    }

    private void UpdateSlotPosition()
    {
        if (_formation == null || _slotTarget == null)
            return;
        
        _slotTarget.position = _formation.GetAgentTargetPosition(this);
    }

    public void SetFormation(FormationController formation, int slotIndex)
    {
        _formation = formation;
        _slotIndex = slotIndex;

        _targetSlotPos = formation.GetSlotPosition(slotIndex);

        if (!_hasSlotPosition)
        {
            _currentSlotPos = _targetSlotPos;
            _hasSlotPosition = true;
        }
    }

    private void OnDestroy()
    {
        if (_slotTarget != null)
            Destroy(_slotTarget.gameObject);
    }
}
