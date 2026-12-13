using PurrNet;
using static UnityEditor.MaterialProperty;

public class UnitGroup
{
    float _health;
    float _armour;
    float _attack;

    float _currentHealth;
    float _bonusAttack;
    float _bonusArmour;

    public PlayerID PlayerID { get; private set; }
    public float Health { get { return _currentHealth; } }
    public float TotalArmour { get { return _armour + _bonusArmour; } }
    public float TotalAttack { get { return _attack + _bonusAttack; } }

    public float BaseHealth { get { return _health; } }
    public float BaseArmour { get { return _health; } }
    public float BaseAttack { get { return _health; } }



    public bool IsMelee { get; private set; }
    public bool CanSupport { get; private set; }

    public string GUID { get; private set; }
    public int Initiative { get; private set; }
    public int BonusInitiative { get; private set; }
    public int UnitCount { get; private set; }
    public UnitType GroupType { get; private set; }



    public UnitGroup(PlayerID playerID, Group group)
    {
        PlayerID = playerID;
        _health = group.Health;
        _currentHealth = _health;
        _armour = group.Armour;
        _attack = group.Attack;

        GUID = group.GUID;
        Initiative = group.Initiative;
        UnitCount = group.ListOfUnits.Count;
        GroupType = group.GroupType;

        IsMelee = group.IsMelee;
        CanSupport = group.Armour > 0;
    }

    public float GetHealthPercentage()
    {
        return _currentHealth / _health;
    }

    public void SetBonusInitiative(int bonus)
    {
        BonusInitiative = bonus;
    }

    public void TakeDamage(float damage)
    {
        float damageAfterArmour = damage - TotalArmour;
        if (damageAfterArmour < 0) 
            damageAfterArmour = 0;

        _currentHealth -= damageAfterArmour;

        _bonusArmour = 0;
    }

    public void GainBonusAttack(float attackBonus)
    {
        _bonusAttack += attackBonus;
    }

    public void GainBonusArmour(float armourBonus)
    {
        _bonusArmour += armourBonus;
    }

    public void ResetBonusAttack()
    {
        _bonusAttack = 0;
    }
}
