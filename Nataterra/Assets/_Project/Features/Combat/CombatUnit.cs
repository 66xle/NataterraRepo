using PurrNet;
using UnityEngine;

public class CombatUnit : NetworkBehaviour
{
    float _maxHealth;
    float _currentHealth;

    float _armour;
    float _bonusArmour;

    int _unitAmount;

    public void SetData(int health, int armour, int unitAmount)
    {
        _maxHealth = health;
        _currentHealth = _maxHealth;

        _armour = armour;
        _bonusArmour = 0;

        _unitAmount = unitAmount;
    }
}
