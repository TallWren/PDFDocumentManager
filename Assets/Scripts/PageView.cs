using UnityEngine;
using UnityEngine.UI;

public class PageView : MonoBehaviour
{

    Image image;

    void Awake()
    {
        image = GetComponent<Image>();
    }

    public void UpdateImage(Sprite sprite)
    {
        image.sprite = sprite;
    }

}
