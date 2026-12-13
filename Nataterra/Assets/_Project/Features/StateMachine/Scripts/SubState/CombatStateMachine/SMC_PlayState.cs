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

        selectedGroup = null;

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

            if (!IsGroupAlly())
            {
                if (!selectedGroup.CanSupport) return;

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

    bool IsGroupAlly()
    {
        if (selectedGroup.PlayerID == CombatCtx.localPlayer.Value)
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

    void DebugSelectedUnit()
    {
        if (selectedGroup != null)
        {
            var unit = CombatCtx.GetCombatGroup(selectedGroup.GUID);
            DrawBasics.VectorFrom(unit.transform.position + Vector3.up * 7f, -Vector3.up * 2f, Color.lightBlue, 0.5f);
        }
    }
}
