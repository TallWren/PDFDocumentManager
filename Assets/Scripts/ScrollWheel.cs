using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// This class' purpose is to allow the user to scroll with the mouse wheel over Pages.
public class ScrollWheel : MonoBehaviour 
{ 
    public Scrollbar scroll;
    public float speed;
    public void Scrolling(BaseEventData data)
    {
        PointerEventData ped = (PointerEventData)data;
        scroll.value += ped.scrollDelta.y * speed;
    }
}
