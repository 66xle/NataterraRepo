using Alchemy.Serialization;
using Artifice;
using HunterGoodin.DynamicObjectPooler;
using PurrNet;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[AlchemySerialize]
public partial class UIManager : MonoBehaviour
{
    [SerializeField] TMP_Text PhaseTitle;
    [SerializeField] Button EndPhaseButton;
    
    [Header("Development")]
    [SerializeField] GameObject UnitUIPrefab;
    [SerializeField] Transform UnitUIParent;

    [Header("Selection")]
    [SerializeField] GameObject UnitSelectionIcon;
    [SerializeField] Transform UnitSelectionParent;
    [SerializeField] GameObject SelectionPopup;
    [SerializeField] GameObject PopupSelectionIcon;
    [SerializeField] Transform PopupContent;

    [Header("Combat")]
    [SerializeField] GameObject CombatIcon;
    [SerializeField] Transform CombatIconParent;
    [SerializeField] GameObject CombatInfo;
    [SerializeField] Button Faction1Button;
    [SerializeField] TMP_Text Faction1Text;
    [SerializeField] Button Faction2Button;
    [SerializeField] TMP_Text Faction2Text;

    [Header("Prep")]
    [SerializeField] GameObject GroupIconPrefab;
    [SerializeField] Transform GroupIconParent;

    [Header("Initiative")]
    [SerializeField] GameObject UnitInitiativeUI;
    [SerializeField] Transform UnitInitiativeParent;

    [Header("Biome")]
    [SerializeField] BiomeUI BiomeUI;

    [Header("Victory")]
    [SerializeField] GameObject VictoryUI;
    [SerializeField] TMP_Text VictoryText;

    [Header("End Round")]
    [SerializeField] GameObject EndRoundUI;

    [AlchemySerializeField, NonSerialized]
    public Dictionary<UnitType, Sprite> DictUnitTextures = new();

    Dictionary<int, GameObject> _dictCombatIcon = new();

    List<UnitUI> _listOfUnitUI = new();

    MapStateMachine MapCtx;
    CombatStateMachine CombatCtx;
    UnitSelectionRadial _radical;
    List<UnitSelectionIcon> _icons = new();
    List<GameObject> _popups = new();

    List<GameObject> _unitInitiativeUI = new();
    List<GameObject> _groupIcons = new();

    private void Awake()
    {
        InstanceHandler.RegisterInstance(this);
        UnitSelectionParent.TryGetComponent<UnitSelectionRadial>(out _radical);
    }

#if UNITY_EDITOR
    private void Start()
    {
        CombatCtx = InstanceHandler.GetInstance<CombatStateMachine>();
    }
#endif

    private void OnDestroy()
    {
        InstanceHandler.UnregisterInstance<UIManager>();
    }

    public void Setup()
    {
        MapCtx = InstanceHandler.GetInstance<MapStateMachine>();
        CombatCtx = InstanceHandler.GetInstance<CombatStateMachine>();
    }

    #region Units

    public void SpawnUnitUI(UnitData data)
    {
        // Spawn UI
        UnitUI ui = Instantiate(UnitUIPrefab, UnitUIParent).GetComponent<UnitUI>();
        ui.SetData(data);
        _listOfUnitUI.Add(ui);
    }

    public void UpdateUnitAvaliable(UnitType type, int amount)
    {
        int index = ((int)type / 10) % 10;

        _listOfUnitUI[index].SetUnitAvailiable(amount);
    }

    #endregion

    #region Show Phase

    public async Task ShowPhaseUI(string text)
    {
        PhaseTitle.text = text;
        PhaseTitle.transform.parent.gameObject.SetActive(true);

        await Task.Delay(1000);

        PhaseTitle.transform.parent.gameObject.SetActive(false);
    }

    public async Task ShowFactionTurn(string text)
    {
        PhaseTitle.text = text;
        PhaseTitle.transform.parent.gameObject.SetActive(true);

        await Task.Delay(1000);

        PhaseTitle.transform.parent.gameObject.SetActive(false);
    }

    #endregion

    #region End Phase Button

    public void TriggerEndPhaseButton()
    {
        // Disable button
        EnableEndPhaseButton(false);

        MapCtx.OnRequestEndPhase?.Invoke();
    }

    public void EnableEndPhaseButton(bool value)
    {
        EndPhaseButton.interactable = value;
    }

    #endregion

    #region Unit Selection

    public void ShowSelectionIcons(Dictionary<UnitType, Group> dictTypes, Vector3 spawnPosition)
    {
        List<UnitSelectionIcon> icons = new();

        foreach (UnitType type in dictTypes.Keys)
        {
            Dictionary<int, List<Unit>> dictMovementUnits = new();

            Group group = dictTypes[type];

            foreach (Unit unit in group.ListOfUnits)
            {
                if (dictMovementUnits.ContainsKey(unit.CurrentMovement))
                {
                    dictMovementUnits[unit.CurrentMovement].Add(unit);
                }
                else
                {
                    dictMovementUnits[unit.CurrentMovement] = new List<Unit> { unit };
                }
            }

            GameObject icon = ObjectPoolManager.Instance.SpawnObject(UnitSelectionIcon, UnitSelectionParent, Quaternion.identity, ObjectPoolManager.PoolType.SelectionIcon);

            UnitSelectionIcon selectionIcon = icon.GetComponent<UnitSelectionIcon>();
            selectionIcon.SetData(DictUnitTextures[type].texture, type, dictMovementUnits);

            icons.Add(selectionIcon);
        }

        _icons = icons;
        _radical.SetIcons(icons, spawnPosition);
    }

    public void ClearSelectionIcons()
    {
        if (_icons.Count == 0) 
            return;

        foreach (UnitSelectionIcon icon in _icons)
        {
            ObjectPoolManager.Instance.ReturnObjectToPool(icon.gameObject, ObjectPoolManager.PoolType.SelectionIcon);
        }

        _icons.Clear();
        ShowSelectionPopup(false);
    }

    public void ShowSelectionPopup(bool active, UnitSelectionIcon icon = null)
    {
        SelectionPopup.SetActive(active);

        if (!active)
            return;

        foreach (GameObject obj in _popups)
        {
            ObjectPoolManager.Instance.ReturnObjectToPool(obj, ObjectPoolManager.PoolType.SelectionIcon);
        }
        _popups.Clear();

        foreach (int movement in icon.ListOfMovement)
        {
            GameObject popup = ObjectPoolManager.Instance.SpawnObject(PopupSelectionIcon, PopupContent, Quaternion.identity, ObjectPoolManager.PoolType.SelectionIcon);
            _popups.Add(popup);

            UnitSelectionPopup unitSelectionPopup = popup.GetComponent<UnitSelectionPopup>();
            unitSelectionPopup.SetData(icon, movement, DictUnitTextures[icon.GetUnitType()]);
        }
    }

    #endregion

    #region Combat

    public void EnableCombatIcon(int cellIndex, Vector3 position, bool enable)
    {
        if (enable)
        {
            if (_dictCombatIcon.ContainsKey(cellIndex))
                return;

            GameObject icon = ObjectPoolManager.Instance.SpawnObject(CombatIcon, CombatIconParent, Quaternion.identity, ObjectPoolManager.PoolType.CombatIcon);
            icon.transform.position = position;

            _dictCombatIcon.Add(cellIndex, icon);
        }
        else
        {
            if (!_dictCombatIcon.TryGetValue(cellIndex, out GameObject icon))
                return;

            ObjectPoolManager.Instance.ReturnObjectToPool(icon, ObjectPoolManager.PoolType.CombatIcon);

            _dictCombatIcon.Remove(cellIndex);
        }
    }

    public void ShowCombatInfo(Base faction1, Base faction2, int cellIndex)
    {
        CombatInfo.SetActive(true);

        Faction1Button.onClick.RemoveAllListeners();
        Faction1Button.onClick.AddListener(() => BattleComplete(faction1, faction2, cellIndex));
        Faction1Text.text = faction1.ToString();

        Faction2Button.onClick.RemoveAllListeners();
        Faction2Button.onClick.AddListener(() => BattleComplete(faction2, faction1, cellIndex));
        Faction2Text.text = faction2.ToString();
    }

    public void BattleComplete(Base winner, Base loser, int cellIndex)
    {
        CombatInfo.SetActive(false);

        Debug.Log($"{winner}, {loser}, {cellIndex}");

        MapCtx.ServerBattleComplete(winner, loser, cellIndex);
        MapCtx.OnBattleComplete?.Invoke(cellIndex); 
    }

    #endregion

    public void ShowVictoryUI(VictoryCondition victory)
    {
        Time.timeScale = 0;

        VictoryUI.SetActive(true);

        VictoryText.text = $"{victory.Winner} has won. {victory.Title}: {victory.Description}";
    }


    public void ShowGroupIcons(List<GroupData> groups)
    {
        foreach (GroupData group in groups)
        {
            GameObject groupIcon = Instantiate(GroupIconPrefab, group.Position + new Vector3(0, 2f, 0), Quaternion.identity, GroupIconParent);
            _groupIcons.Add(groupIcon);

            groupIcon.GetComponent<GroupIcon>().SetData(DictUnitTextures[group.UnitType]);
        }
    }

    public void DisableGroupIcons()
    {
        foreach (GameObject group in _groupIcons)
        {
            Destroy(group);
        }
    }

    public void ClientReady()
    {
        CombatCtx.OnClientReady?.Invoke();
    }

    public void ShowInitiativeUI(List<UnitGroup> groups)
    {
        ClearInitiativeUI();

        foreach (UnitGroup group in groups)
        {
            GameObject unitInitiative = Instantiate(UnitInitiativeUI, UnitInitiativeParent);
            _unitInitiativeUI.Add(unitInitiative);

            unitInitiative.GetComponent<UnitInitiativeUI>().SetData(DictUnitTextures[group.GroupType], (group.Initiative + group.BonusInitiative).ToString());
        }
    }

    public void ClearInitiativeUI()
    {
        foreach (GameObject gameObj in _unitInitiativeUI)
        {
            Destroy(gameObj);
        }
    }
    

    public async Task ShowBiomeUI(string name, string effect, Essence e1, Essence e2)
    {
        BiomeUI.gameObject.SetActive(true);

        BiomeUI.SetData(name, effect, e1, e2);

        await Task.Delay(1500);

        BiomeUI.gameObject.SetActive(false);
    }


    public void ShowEndRoundUI()
    {
        EndRoundUI.SetActive(true);
    }

    public void EndRoundReady(bool isContinue)
    {
        CombatCtx.OnEndRoundReady?.Invoke(isContinue);
        EndRoundUI.SetActive(false);
    }


}
