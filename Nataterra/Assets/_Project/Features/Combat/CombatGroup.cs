using PurrNet;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CombatGroup : NetworkBehaviour
{
    [SerializeField] Slider HealthSlider;
    [SerializeField] TMP_Text ArmourText;

    
    public string GUID { get; private set; }
    public bool IsMeleeRow { get; private set; }

    public void SetData(string guid, bool isMeleeRow)
    {
        GUID = guid;
        IsMeleeRow = isMeleeRow;
    }

    public void UpdateUI(UnitGroup group)
    {
        HealthSlider.value = group.GetHealthPercentage();
        ArmourText.text = group.TotalArmour.ToString();
    }
}
