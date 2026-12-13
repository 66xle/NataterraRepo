using DrawXXL;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using UnityEngine;
using PurrNet;
public class SMC_PlayState : GameplayBaseState
{
    UnitGroup selectedGroup;

    public SMC_PlayState(StateMachineManager context, GameplayStateFactory combatStateFactory) : base(context, combatStateFactory)
    {

    }

    public override void EnterState()
    {
        Debug.Log("Entered Play State");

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

    }

    void SelectGroup()
    {
        if (RaycastUnitGroup(out UnitGroup unitGroup))
        {
            if (IsGroupInPlay(unitGroup.GUID))
            {
                selectedGroup = unitGroup;
                Debug.Log("selected unit");
            }
        }
    }

    void TakeAction()
    {
        if (selectedGroup == null)
            return;

        if (RaycastUnitGroup(out UnitGroup unitGroup))
        {
            if (unitGroup == selectedGroup)
                return;

            if (IsGroupAlly())
            {
                // support action
                Debug.Log("support");
                return;
            }

            // attack action
            Debug.Log("attack");
        }
    }

    bool RaycastUnitGroup(out UnitGroup unitGroup)
    {
        unitGroup = null;

        Ray inputRay = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(inputRay, out RaycastHit hit, Mathf.Infinity))
        {
            GameObject unitObj = hit.collider.transform.root.gameObject;

            if (!unitObj.CompareTag("Unit"))
                return false;

            unitGroup = unitObj.GetComponent<UnitGroup>();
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
            DrawBasics.VectorFrom(selectedGroup.transform.position + Vector3.up * 7f, -Vector3.up * 2f, Color.lightBlue, 0.5f);
        }
    }
}
