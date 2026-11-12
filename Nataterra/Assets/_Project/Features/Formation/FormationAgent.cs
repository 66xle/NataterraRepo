
using UnityEngine;
using Pathfinding;

public class FormationAgent : MonoBehaviour
{
    private FormationController _formation;
    private AIDestinationSetter _destinationSetter;
    private AIPath _aiPath;
    private CorridorPositionConstraint _constraint;

    private int _slotIndex;
    private Transform _slotTarget;

    public int SlotIndex => _slotIndex;
    public FormationController Formation => _formation;


    private void Awake()
    {
        
    }

    private void Update()
    {
        if (_formation == null || _aiPath == null)
            return;

        _aiPath.maxSpeed = _formation.AgentSpeed;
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

    public void SetFormation(
        FormationController formation,
        int slotIndex
    )
    {
        _formation = formation;
        _slotIndex = slotIndex;
    }

    private void OnDestroy()
    {
        if (_slotTarget != null)
            Destroy(_slotTarget.gameObject);
    }
}
