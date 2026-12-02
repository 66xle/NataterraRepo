using UnityEngine;


public enum Base
{
    Beasts = 0,
    Velathi = 1,
    Humans = 2,
    Naga = 3,
    None = -1
}

public static class BaseHelper
{
    public static Base GetUnitFaction(UnitType type)
    {
        int index = (int)type;

        if (index >= 100 && index < 200)
            return Base.Beasts;
        else if (index >= 200 && index < 300)
            return Base.Velathi;
        else if (index >= 300 && index < 400)
            return Base.Humans;
        else if (index >= 400 && index < 500)
            return Base.Naga;


        Debug.Log($"BaseHelper: GetUnitFaction(): Base not found for {type}");
        return Base.None;
    }
}