using DrawXXL;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using UnityEngine;
using PurrNet;
using Unity.VisualScripting;
public class SMC_PlayState : GameplayBaseState
{
    UnitGroup selectedGroup;

    public SMC_PlayState(StateMachineManager context, GameplayStateFactory combatStateFactory) : base(context, combatStateFactory)
    {

    }

    public override void EnterState()
    {
        Debug.Log("Entered Play State");

        SetSelectedGroup();

        CombatCtx.SwitchState += SwitchState;

        InputManager.Instance.OnLeftClickEvent += SelectGroup;
        InputManager.Instance.OnRightClickEvent += TakeAction;
    }

    public override void UpdateState() 
    {
        DebugSelectedUnit();
    }

    public override void FixedUpdateState() { }
    public override void ExitState()
    {
        selectedGroup = null;

        CombatCtx.SwitchState -= SwitchState;

        InputManager.Instance.OnLeftClickEvent -= SelectGroup;
        InputManager.Instance.OnRightClickEvent -= TakeAction;
    }

    public override void CheckSwitchState() { }

    public override void InitializeSubState() { }

    void SwitchState(GameplayState state)
    {
        switch (state)
        {
            case GameplayState.Waiting:
                SwitchState(Factory.Waiting());
                return;
            default:
                Debug.LogError("State not found");
                return;
        }
    }

    void SelectGroup()
    {
        if (RaycastUnitGroup(out UnitGroup group))
        {
            if (IsGroupInPlay(group.GUID))
            {
                selectedGroup = group;
                Debug.Log("selected group");
            }
        }
    }

    void TakeAction()
    {
        if (selectedGroup == null)
            return;

        if (RaycastUnitGroup(out UnitGroup group))
        {
            if (group.GUID == selectedGroup.GUID)
                return;

            IActionCommand command;

            if (IsGroupAlly(group))
            {
                // support action
                Debug.Log("support");
                command = CreateCommand.SupportGroup(selectedGroup.GUID, group.GUID, true);
            } 
            else
            {
                if (!CombatCtx.IsGroupAttackable(selectedGroup, group))
                    return;

                // attack action
                Debug.Log("attack");
                command = CreateCommand.AttackGroup(selectedGroup.GUID, group.GUID);
            }

            CombatCtx.SendCommandToServer(command);
        }
    }

    bool RaycastUnitGroup(out UnitGroup group)
    {
        group = null;

        Ray inputRay = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(inputRay, out RaycastHit hit, Mathf.Infinity))
        {
            GameObject unitObj = hit.collider.transform.root.gameObject;

            if (!unitObj.CompareTag("Unit"))
                return false;

            CombatGroup combat = unitObj.GetComponent<CombatGroup>();
            group = CombatCtx.GetUnitGroup(combat.GUID);
            return true;
        }

        return false;
    }

    bool IsGroupAlly(UnitGroup unitGroup)
    {
        if (selectedGroup.PlayerID == unitGroup.PlayerID)
        {
            return true;
        }

        return false;
    }

    bool IsGroupInPlay(string guid)
    {
        foreach (UnitGroup group in CombatCtx.PlayUnitGroups)
        {
            if (group.GUID == guid)
            {
                return true;
            }
        }

        return false;
    }

    void SetSelectedGroup()
    {
        if (CombatCtx.PlayUnitGroups.Count == 1)
            selectedGroup = CombatCtx.PlayUnitGroups[0];

        // Let player select group
    }

    void DebugSelectedUnit()
    {
        if (selectedGroup != null)
        {
            var unit = CombatCtx.GetCombatGroup(selectedGroup.GUID);
            DrawShapes.Cube(unit.transform.position + new Vector3(0, 1.5f, 0), unit.transform.localScale * 1.5f, Color.purple);

            foreach (UnitGroup group in CombatCtx.DictUnitGroups.Values)
            {
                // Same group
                if (selectedGroup.GUID == group.GUID) continue;

                CombatGroup combatGroup = CombatCtx.GetCombatGroup(group.GUID);

                RaycastUnitGroup(out UnitGroup hitGroup);
                float YOffset = hitGroup == null || hitGroup.GUID != group.GUID ? 0f : -1f;

                if (selectedGroup.PlayerID == group.PlayerID)
                {
                    // Ally

                    DrawBasics.VectorFrom(combatGroup.transform.position + Vector3.up * (7f + YOffset), -Vector3.up * (2f - YOffset), Color.lightBlue, 0.5f);
                } 
                else
                {
                    // Enemy

                    if (selectedGroup.IsMelee)
                    {
                        // Selected Group is in ranged row
                        if (!unit.IsMeleeRow) continue;

                        // Enemy is in ranged row
                        if (!combatGroup.IsMeleeRow) continue;
                    }

                    DrawBasics.VectorFrom(combatGroup.transform.position + Vector3.up * (7f + YOffset), -Vector3.up * (2f - YOffset), Color.orangeRed, 0.5f);
                }
            }
        }
    }
}
