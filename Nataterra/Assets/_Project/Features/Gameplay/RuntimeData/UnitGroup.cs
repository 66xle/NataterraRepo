using UnityEngine;

public class UnitGroup
{
    float _health;
    float _armour;

    float _currentHealth;
    float _bonusAttack;
    float _bonusArmour;

    public float Health { get { return _health; } }
    public float Armour { get { return _armour + _bonusArmour; } }

    public string GUID { get; private set; }
    public int Initiative { get; private set; }
    public int UnitCount { get; private set; }

    

    public UnitGroup(Group group)
    {
        _health = group.Health;
        _armour = group.Armour;

    }

}
