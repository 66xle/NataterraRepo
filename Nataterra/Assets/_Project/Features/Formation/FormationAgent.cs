
using UnityEngine;
using Pathfinding;

public class FormationAgent : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FormationController _formation;
    [SerializeField] private AIDestinationSetter _destinationSetter;


    private AIPath _aiPath;

    private int _slotIndex;
    private Transform _slotTarget;

    public int SlotIndex => _slotIndex;

    private void Awake()
    {
        _aiPath = GetComponent<AIPath>();
        _aiPath.maxSpeed = _formation.AgentSpeed;

        GameObject target = new GameObject($"{name}_FormationTarget");
        _slotTarget = target.transform;

        _destinationSetter.target = _slotTarget;
    }

    private void LateUpdate()
    {
        UpdateSlotPosition();
    }

    private void UpdateSlotPosition()
    {
        if (_formation == null)
            return;

        _slotTarget.position = _formation.GetAgentTargetPosition(this);
    }

    public void SetFormation(FormationController formation, int slotIndex)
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
