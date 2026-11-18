using PurrNet;
using UnityEngine;

public class CombatSystem : NetworkBehaviour
{
    GameplaySystem _gs;
    private void Awake()
    {
        _gs = GetComponentInParent<GameplaySystem>();
    }

    public void SpawnUnit(PlayerID playerID, UnitType type)
    {

    }
}
