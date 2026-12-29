using UnityEngine;
using UnityEngine.UI;

public class GroupIcon : MonoBehaviour
{
    Image _image;

    private void Awake()
    {
        _image = GetComponent<Image>();
    }

    public void SetData(Sprite sprite)
    {
        _image.sprite = sprite;
    }
}
