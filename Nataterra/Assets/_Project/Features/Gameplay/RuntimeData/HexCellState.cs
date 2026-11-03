using PurrNet;
using PurrNet.Packing;
using System.Collections.Generic;
using UnityEngine;

public class HexCellState : IPackedAuto
{
    public Biome Biome = Biome.None;
    public Resource Resource = Resource.None;
    public Base Faction = Base.None;

    public Dictionary<PlayerID, Dictionary<UnitType, Group>> DictOfGroups;

    public bool IsInCombat;
    public PlayerID? Attacker;

    public HexCellState(HexCellData cell)
    {
        Biome = cell.biome;
        Resource = cell.resource;
        Faction = cell.faction;

        DictOfGroups = new();

        IsInCombat = false;
        Attacker = null;
    }

    public HexCellState(HexCellState state)
    {
        Biome = state.Biome;
        Resource = state.Resource;
        Faction = state.Faction;

        DictOfGroups = state.DictOfGroups;

        IsInCombat = state.IsInCombat;
        Attacker = state.Attacker;
    }
}
