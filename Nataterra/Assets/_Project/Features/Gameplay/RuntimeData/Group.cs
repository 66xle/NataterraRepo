using PurrNet.Packing;
using System;
using System.Collections.Generic;
using UnityEngine;


public class Group : IPackedAuto
{
    public string GUID { get; private set; }
    public int BonusInitiative { get; private set; }

    public List<Unit> ListOfUnits;
    public bool IsMelee => ListOfUnits[0].IsMelee;
    public int MaxGroup => ListOfUnits[0].Group;
    public UnitType GroupType => ListOfUnits[0].UnitType;


    public int Attack => ListOfUnits[0].Attack;
    public int Armour => ListOfUnits[0].Armour;
    public int Health => ListOfUnits[0].Health;
    public int Initiative => ListOfUnits[0].Initiative;

    public Group() 
    { 
        ListOfUnits = new List<Unit>();
        GUID = Guid.NewGuid().ToString();
    }

    public Group(Unit unit)
    {
        ListOfUnits = new List<Unit>() { unit };
        GUID = Guid.NewGuid().ToString();
    }

    public Group(Group group)
    {
        ListOfUnits = new();
        GUID = group.GUID;
        BonusInitiative = group.BonusInitiative;

        foreach (Unit unit in group.ListOfUnits)
        {
            ListOfUnits.Add(new Unit(unit));
        }
    }

    public void SetBonusInitiative(int bonus)
    {
        BonusInitiative = bonus;
    }
}
