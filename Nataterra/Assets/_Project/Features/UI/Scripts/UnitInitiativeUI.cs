using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UnitInitiativeUI : MonoBehaviour
{
    [SerializeField] Image Image;
    [SerializeField] TMP_Text InitivativeText;

    public void SetData(Sprite sprite, string text)
    {
        Image.sprite = sprite;
        InitivativeText.text = text;
    }
}
