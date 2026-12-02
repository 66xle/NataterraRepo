using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Biome Data", menuName = "Scriptable/Create Biome Data", order = 3)]
public class BiomeData : ScriptableObject
{
    public string Name;
    public string Effect;
    public Biome Biome;
    public List<Essence> Essences;
}
