using Alchemy.Serialization;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[AlchemySerialize]
public partial class BiomeUI : MonoBehaviour
{
    [SerializeField] TMP_Text Title;
    [SerializeField] TMP_Text Effect;
    [SerializeField] GameObject EssencePrefab;
    [SerializeField] Transform EssenceParent;

    //[AlchemySerializeField, NonSerialized]
    //public Dictionary<Essence, Sprite> DictEssenceSprites = new();

    [AlchemySerializeField, NonSerialized]
    public Dictionary<Essence, Color> DictEssenceColor = new();

    public void SetData(string title, string effect, Essence essence1, Essence essence2)
    {
        Title.text = title;
        Effect.text = effect;

        GameObject esseneceObj1 = Instantiate(EssencePrefab, EssenceParent);
        //esseneceObj1.GetComponent<Image>().sprite = DictEssenceSprites[essence1];
        esseneceObj1.GetComponent<Image>().color = DictEssenceColor[essence1];

        GameObject esseneceObj2 = Instantiate(EssencePrefab, EssenceParent);
        //esseneceObj2.GetComponent<Image>().sprite = DictEssenceSprites[essence2];
        esseneceObj2.GetComponent<Image>().color = DictEssenceColor[essence2];
    }
}
