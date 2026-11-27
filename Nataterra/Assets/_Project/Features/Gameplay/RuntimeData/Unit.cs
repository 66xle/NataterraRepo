using System;
using UnityEngine;

public class Unit
{
    public string GUID { get; private set; }
    public UnitType UnitType { get; private set; }

    public int CellOrigin;
    public int CurrentMovement;


    public int Attack { get; private set; }
    public int Armour { get; private set; }
    public int Health { get; private set; }
    public int Initiative { get; private set; }
    public int Group { get; private set; }
    public int Movement { get; private set; }

    public bool IsFlying { get; private set; }
    public bool IsMelee { get; private set; }

    public Unit(UnitData data, int cellOrigin)
    {
        GUID = Guid.NewGuid().ToString();
        UnitType = data.UnitType;

        Attack = data.Attack;
        Armour = data.Armour;
        Health = data.Health;
        Initiative = data.Initiative;
        Group = data.Group;
        Movement = data.Movement;

        IsFlying = data.IsFlying;
        IsMelee = data.IsMelee;

        CellOrigin = cellOrigin;
        CurrentMovement = Movement;
    }

    public Unit(Unit unit)
    {
        GUID = unit.GUID;
        UnitType = unit.UnitType;

        Attack = unit.Attack;
        Armour = unit.Armour;
        Health = unit.Health;
        Initiative = unit.Initiative;
        Group = unit.Group;
        Movement = unit.Movement;

        IsFlying = unit.IsFlying;
        IsMelee = unit.IsMelee;

        CellOrigin = unit.CellOrigin;
        CurrentMovement = unit.CurrentMovement;
    }
}
