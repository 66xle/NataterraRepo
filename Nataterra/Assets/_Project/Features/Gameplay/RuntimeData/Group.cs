using PurrNet.Packing;
using System.Collections.Generic;
using UnityEngine;


public class Group : IPackedAuto
{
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
    }

    public Group(Unit unit)
    {
        ListOfUnits = new List<Unit>() { unit };
    }

    public Group(Group group)
    {
        ListOfUnits = new();

        foreach (Unit unit in group.ListOfUnits)
        {
            ListOfUnits.Add(new Unit(unit));
        }
    }

    public Group CreateGroupOverflow()
    {
        Group group = new();

        while (ListOfUnits.Count > MaxGroup)
        {
            Unit unit = ListOfUnits[ListOfUnits.Count - 1];
            ListOfUnits.Remove(unit);

            group.ListOfUnits.Add(unit);
        }

        return group;
    }
}
