using UnityEngine;
using System.Collections.Generic;

public class SelectionManager : MonoBehaviour
{
    public GameObject selectionPrefab;
    public GameObject selectorRodPrefab;
    public Canvas selectionCanvas;                          // This is a container for the canvas that holds the selection graphics.
    public Page lastSelectedPage;
    Document compareDoc;

    Queue<GameObject> selectionQueue;
    List<GameObject> activeSelectors;
    List<Document> selectionDocList;
    GameObject selectorRod;
    UIMain UI;

    float selectionSizeX, selectionSizeY, selectionSizeZ = 1;
    
    void Start()
    {
        UI = GetComponent<UIMain>();
        activeSelectors = new List<GameObject>();
        selectionQueue = new Queue<GameObject>();
        selectionDocList = new List<Document>();

        selectorRod = (GameObject)Instantiate(selectorRodPrefab, selectionCanvas.transform);
        selectorRod.SetActive(false);

        selectionSizeX = selectionSizeY = selectionSizeZ = 1;
        RegisterEvents();
    }

    public void ClearSelectors()
    {
        for (int i = 0; i < activeSelectors.Count; i++)
        {
            RemoveSelector(activeSelectors[i]);
        }
        activeSelectors.Clear();

    }

    void RegisterEvents()
    {
        UI.documentClickEvent += DocumentClicked;
        UI.pageClickEvent += PageClicked;
        UI.escapeKeyDownEvent += EscapeKeyDown;
    }

    public void RegisterWithFolder()
    {
        Folder.activeFolder.removalEvent += OnFolderRemoval;
    }

    void OnFolderRemoval()
    {
        ClearSelectors();
    }

    public void RemoveSelector(GameObject go)
    {
        Page tempPage = go.transform.parent.GetComponent<Page>();
        if (tempPage.IsSelected() == false)
        {
            return;
        }
        tempPage.selection = null;
        go.SetActive(false);
        go.transform.SetParent(selectionCanvas.transform);
        selectionQueue.Enqueue(go);
        tempPage.Deselect();
        UI.draggablePageList.Remove(tempPage);
        //imageViewer.RemovePage(tempPage);
    }

    public void AddSelector(Page page)
    {
        if (page.IsSelected())
        {
            return;
        }
        if (selectionQueue.Count <= 0)
        {   // If we are out of selection prefabs, spawn a new one.
            selectionQueue.Enqueue((GameObject)Instantiate(selectionPrefab, selectionCanvas.transform));
        }

        GameObject tempGO = (GameObject)selectionQueue.Dequeue();
        tempGO.transform.position = page.transform.position;
        tempGO.transform.SetParent(page.transform);
        page.selection = tempGO;
        activeSelectors.Add(tempGO);
        tempGO.SetActive(true);
        page.Select();
        tempGO.transform.localScale = new Vector3(selectionSizeX, selectionSizeY, selectionSizeZ);

        UI.draggablePageList.Add(page);
        // imageViewer.AddPage(page);
    }

    

    public void UpdateSelectionSize(float value)
    {
        selectionSizeX = selectionSizeY = selectionSizeZ = value;
        foreach (GameObject obj in activeSelectors)
        {
            obj.transform.localScale = new Vector3(selectionSizeX, selectionSizeY, selectionSizeZ);
        }
    }

    public void PlaceSelectorRod(Vector2 position)
    {
        selectorRod.SetActive(true);
        selectorRod.transform.position = position;
    }

    public void HideSelectorRod()
    {
        selectorRod.SetActive(false);
    }

    public void DocumentClicked (Document doc)
    {
        ClearSelectors();
        lastSelectedPage = null;
        foreach (Page page in doc.pageMap.Values)
        {
            if (lastSelectedPage == null) { lastSelectedPage = page; }
            AddSelector(page);
        }
    }

    public void PageClicked(Page page)
    {
        if (Input.GetKey(KeyCode.LeftControl))
        {   // Holding left control will maintain current selections while also adding more.
            AddSelector(page);
        }
        else if (Input.GetKey(KeyCode.LeftShift) && lastSelectedPage && lastSelectedPage != page)
        {   // Left Shift selects everything between your last selection and your new selection. 
            if (page.myDoc == lastSelectedPage.myDoc)
            {   // If the document of the selected page is the same as the document of the last selected page, the pages needed to highlight are simpler. 
                Document tempDoc = page.myDoc;
                Dictionary<int, Page> tempPageMap = new Dictionary<int, Page>();
                foreach (Page pages in tempDoc.pageMap.Values)
                {
                    tempPageMap.Add(pages.currentOrder, pages);
                }

                int numOfPages = page.currentOrder - lastSelectedPage.currentOrder;
                if (numOfPages < 0)
                {
                    for (int i = -1; i >= numOfPages; i--)
                    {
                        AddSelector(tempPageMap[lastSelectedPage.currentOrder + i]);
                    }
                }
                else
                {
                    for (int i = 1; i <= numOfPages; i++)
                    {
                        AddSelector(tempPageMap[lastSelectedPage.currentOrder + i]);
                    }
                }
            }
            else
            {   // The document of the selected page is not the same. Determine how many documents are between current and target document and select all pages in them. 
                // Then determine which pages in current and target document need to be highlighted.
                selectionDocList.Clear();
                Document doc1 = page.myDoc;
                Document doc2 = lastSelectedPage.myDoc;
                Page page1 = page;
                Page page2 = lastSelectedPage;

                // Make sure the documents are in the correct direction, regardless of which was selected first. 
                if (doc1.Order > doc2.Order)
                {
                    Document tempDoc = doc1;
                    doc1 = doc2;
                    doc2 = tempDoc;
                    Page tempPage = page1;
                    page1 = page2;
                    page2 = tempPage;
                }

                // Add each document between the current and target doc
                foreach (Document doc in Folder.activeFolder.documentMap.Values)
                {
                    if (doc.Order > doc1.Order && doc.Order < doc2.Order)
                    {
                        selectionDocList.Add(doc);
                    }
                }

                foreach (Document doc in selectionDocList)
                {
                    foreach (Page pg in doc.pageMap.Values)
                    {
                        AddSelector(pg);
                    }
                }

                Dictionary<int, Page> tempPageMap1 = new Dictionary<int, Page>();
                Dictionary<int, Page> tempPageMap2 = new Dictionary<int, Page>();
                foreach (Page pages in doc1.pageMap.Values)
                {
                    tempPageMap1.Add(pages.currentOrder, pages);
                }

                foreach (Page pages in doc2.pageMap.Values)
                {
                    tempPageMap2.Add(pages.currentOrder, pages);
                }

                for (int i = page1.currentOrder; i <= doc1.pageMap.Count; i++)
                {
                    AddSelector(tempPageMap1[i]);
                }

                for (int i = 1; i <= page2.currentOrder; i++)
                {
                    AddSelector(tempPageMap2[i]);
                }
            }
        }
        else
        {   // If no key is held, assume we want to refresh all selection and start anew with the primary selector on the page clicked.
            ClearSelectors();
            AddSelector(page);
        }
        lastSelectedPage = page;
        
    }
        
    public void EscapeKeyDown()
    {
        lastSelectedPage = null;
        ClearSelectors();
    }
}
