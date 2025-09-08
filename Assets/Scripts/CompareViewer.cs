using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class CompareViewer : ImageViewer
{
    protected override void Start()
    {
        base.Start();
        gameObject.SetActive(false);
        gameObject.GetComponent<ScrollRect>().verticalScrollbar.gameObject.SetActive(false);
    }

    protected override void RegisterEvents()
    {
        UI.documentCompared += DocumentClicked;
        UI.pageCompared += PageClicked;
        UI.escapeKeyDownEvent += EscapeKeyDown;
    }
}
