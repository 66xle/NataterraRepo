using NUnit.Framework;
using PurrNet;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;

public class UISystem : NetworkBehaviour
{
    GameplaySystem _gs;
    ResourceUI _resourceUI;
    UIManager _uiManager;

    private void Awake()
    {
        _gs = GetComponentInParent<GameplaySystem>();
    }

    public void Setup(Base faction)
    {
        _resourceUI = InstanceHandler.GetInstance<ResourceUI>();
        _uiManager = InstanceHandler.GetInstance<UIManager>();

        _uiManager.Setup();
        _gs.AddEventQueue(() => UpdateResourcesUI());

        foreach (FactionData data in GameManager.Instance.ListOfFactions)
        {
            if (faction != data.Settings.Faction)
                continue;

            // Load Units in Development UI
            foreach (UnitData unitData in data.ListOfUnits)
            {
                _uiManager.SpawnUnitUI(unitData);
            }

            break;
        }
    }

#if UNITY_EDITOR
    public void SetupTest()
    {
        _uiManager = InstanceHandler.GetInstance<UIManager>();
    }
#endif

    [TargetRpc]
    public void ResourceUpdateClientUI(PlayerID playerID)
    {
        _gs.AddEventQueue(() => UpdateResourcesUI());
    }

    void UpdateResourcesUI()
    {
        int food = _gs.MSM.FactionState.Food;
        int wood = _gs.MSM.FactionState.Wood;
        int metal = _gs.MSM.FactionState.Metal;

        SetResourceUI(food, wood, metal);

        _gs.RemoveEventQueue();
    }

    public void SetResourceUI(int food, int wood, int metal)
    {
        _resourceUI.SetResource(food, wood, metal);
    }



    [TargetRpc]
    public void UnitAvaliableUpdateClientUI(PlayerID playerID, List<UnitType> units)
    {
        foreach (UnitType type in units)
        {
            int amount = _gs.MSM.FactionState.CurrentUnitAvaliable[type];
            SetUnitAvaliable(type, amount);
        }
    }

    public void SetUnitAvaliable(UnitType type, int amount)
    {
        _uiManager.UpdateUnitAvaliable(type, amount);
    }


    [TargetRpc]
    public void ShowPhaseTitleClient(PlayerID playerID, GameplayState state)
    {
        _gs.AddEventQueue(() => ShowPhaseTitle(state));
    }
    [ObserversRpc]
    public void ShowPhaseTitleToAll(GameplayState state)
    {
        _gs.AddEventQueue(() => ShowPhaseTitle(state));
    }
    async void ShowPhaseTitle(GameplayState state)
    {
        if (state == GameplayState.MovementPhase)
            await _uiManager.ShowPhaseUI("Movement Phase");
        else if (state == GameplayState.ResourcePhase)
            await _uiManager.ShowPhaseUI("Resource Phase");
        else if (state == GameplayState.CombatPhase)
            await _uiManager.ShowPhaseUI("Combat Phase");
        else if (state == GameplayState.DevelopmentPhase)
            await _uiManager.ShowPhaseUI("Development Phase");

        _gs.RemoveEventQueue();
    }

    [ObserversRpc]
    public void ShowFactionTurnToAll(Base faction)
    {
        _gs.AddEventQueue(() => ShowFactionTurn(faction));
    }
    async void ShowFactionTurn(Base faction)
    {
        await _uiManager.ShowFactionTurn($"{faction}'s Turn");

        _gs.RemoveEventQueue();
    }


    public void EnableEndPhaseButton(bool value)
    { 
        _uiManager.EnableEndPhaseButton(value);
    }


    public void ShowSelectionIcons(Dictionary<UnitType, Group> dictTypes, int cellIndex)
    {
        Vector3 position = _gs.TGS.CellGetPosition(cellIndex);
        _uiManager.ShowSelectionIcons(dictTypes, position);
    }

    public void ClearSelectionIcons()
    {
        _uiManager.ClearSelectionIcons();
    }



    [ObserversRpc]
    public void ShowCombatIconToAll(int origin, int destination, bool originIcon, bool destinationIcon)
    {
        Vector3 position = _gs.TGS.CellGetPosition(origin);
        _uiManager.EnableCombatIcon(origin, position, originIcon);

        position = _gs.TGS.CellGetPosition(destination);
        _uiManager.EnableCombatIcon(destination, position, destinationIcon);
    }

    [ObserversRpc]
    public void ShowCombatIconToAll(int cellIndex, bool enableIcon)
    {
        Vector3 position = _gs.TGS.CellGetPosition(cellIndex);
        _uiManager.EnableCombatIcon(cellIndex, position, enableIcon);
    }

    public void ShowCombatInfo(Base faction1, Base faction2, int cellIndex)
    {
        _uiManager.ShowCombatInfo(faction1, faction2, cellIndex);
    }

    
    public void ShowVictoryUI(VictoryCondition victory)
    {
        _uiManager.ShowVictoryUI(victory);
    }


    public void ShowGroupIcons(List<GroupData> groups)
    {
        _uiManager.ShowGroupIcons(groups);
    }

    public void DisableGroupIcons()
    {
        _uiManager.DisableGroupIcons();
    }

    [ObserversRpc]
    public void ShowInitiativeUIToAll(List<UnitGroup> groups)
    {
        _gs.AddEventQueue(() => ShowInitiativeUI(groups));
    }

    async void ShowInitiativeUI(List<UnitGroup> groups)
    {
        _uiManager.ShowInitiativeUI(groups);

        await Task.Delay(1000);

        _gs.RemoveEventQueue();
    }

    [ObserversRpc]
    public void ShowBiomeUIToAll(string name, string effect, Essence e1, Essence e2)
    {
        _gs.AddEventQueue(() => ShowBiomeUI(name, effect, e1, e2));
    }

    async void ShowBiomeUI(string name, string effect, Essence e1, Essence e2)
    {
        await _uiManager.ShowBiomeUI(name, effect, e1, e2);

        _gs.RemoveEventQueue();
    }


    [ObserversRpc]
    public void UpdateUnitGroupUIToAll(List<UnitGroupChange> changes)
    {
        foreach (UnitGroupChange change in changes)
        {
            UnitGroup unit = _gs.CSM.GetUnitGroup(change.GUID);
            CombatGroup group = _gs.CSM.GetCombatGroup(change.GUID);

            group.UpdateUI(unit);
        }
    }

    [ObserversRpc]
    public void ShowEndRoundUIToAll()
    {
        _uiManager.ShowEndRoundUI();
    }
}
