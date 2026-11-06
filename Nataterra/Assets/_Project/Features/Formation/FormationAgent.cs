
using UnityEngine;
using Pathfinding;

public class FormationAgent : MonoBehaviour
{
    private FormationController _formation;
    private AIDestinationSetter _destinationSetter;
    private AIPath _aiPath;

    private int _slotIndex;
    private Transform _slotTarget;

    public int SlotIndex => _slotIndex;

    private void Awake()
    {
        _aiPath = GetComponent<AIPath>();
        _destinationSetter = GetComponent<AIDestinationSetter>();
        _formation = transform.parent.GetComponentInChildren<FormationController>();

        ReachablePathUtility.Configure(_aiPath);

        GameObject target = new GameObject(
            $"{name}_FormationTarget"
        );

        _slotTarget = target.transform;

        if (_destinationSetter != null)
            _destinationSetter.target = _slotTarget;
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
