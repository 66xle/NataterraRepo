using PurrNet;
using UnityEngine;
using UnityEngine.UI;

public class CombatGroup : NetworkBehaviour
{
    [SerializeField] Slider HealthSlider;

    
    public string GUID { get; private set; }

    public void SetData(string guid)
    {
        GUID = guid;
    }

    public void UpdateUI(UnitGroup group)
    {
        HealthSlider.value = group.GetHealthPercentage();
    }
}
