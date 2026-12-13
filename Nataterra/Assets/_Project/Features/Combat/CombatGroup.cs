using PurrNet;
using UnityEngine;

public class CombatGroup : NetworkBehaviour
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

    public void SetData(PlayerID playerID, float health, float armour, float attack, string guid, int unitAmount, bool isMelee)
    {
        _health = health;
        _armour = armour;
        _attack = attack;

        PlayerID = playerID;
        GUID = guid;
        UnitCount = unitAmount;
        IsMelee = isMelee;
        CanSupport = armour > 0;
    }
}
