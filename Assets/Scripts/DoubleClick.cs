using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.EventSystems;

public class DoubleClick : MonoBehaviour, IPointerUpHandler
{
    Document doc;
    float timer = 0;

    void Start()
    {
        doc = GetComponent<Document>();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.clickCount == 2 && Time.time - timer < 1.25)
        {
            UIMain.instance.CollapseDocument(doc);
            eventData.clickCount = 0;
        }
        timer = Time.time;
    }
}