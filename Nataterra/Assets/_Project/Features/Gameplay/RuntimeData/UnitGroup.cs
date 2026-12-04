using PurrNet;

public class UnitGroup : NetworkBehaviour
{
    float _health;
    float _armour;
    float _attack;

    float _currentHealth;
    float _bonusAttack;
    float _bonusArmour;

    public PlayerID PlayerID { get; private set; }
    public float Health { get { return _health; } }
    public float Armour { get { return _armour + _bonusArmour; } }
    public bool IsMelee { get; private set; }

    public string GUID { get; private set; }
    public int Initiative { get; private set; }
    public int UnitCount { get; private set; }

    

    public UnitGroup(PlayerID playerID, Group group)
    {
        PlayerID = playerID;
        _health = group.Health;
        _armour = group.Armour;
        _attack = group.Attack;

        GUID = group.GUID;
        Initiative = group.Initiative;
        UnitCount = group.ListOfUnits.Count;
        IsMelee = group.IsMelee;
    }

    public void SetData(PlayerID playerID, float health, float armour, float attack, string guid, int unitAmount, bool isMelee)
    {
        _health = health;
        _armour = armour;
        _attack = attack;

        PlayerID = playerID;
        GUID = guid;
        UnitCount = unitAmount;
        IsMelee = isMelee;
    }
}
