using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;

public class ImageViewer : MonoBehaviour
{
    Dictionary<int, Page> selectedPageMap;
    Dictionary<int, GameObject> displayedPages;     // SelectedPageMap is for Pages that are selected. DisplayedPages stores the associated gameObjects.
    
    public Transform display;                       // So the image gameobjects know what image to attach to
    public GameObject pageViewPrefab;               // A prefab that is instantiated for each displayed page
    
    //GameObject focusPage;                           // The page we're supposed to be focusing on, ie: the one clicked
    //ScrollRect scrollRect;                          // ScrollRect gameobject for controlling which image is displayed
    GridLayoutGroup grid;                           // Ref to the grid layout object so we can control the size of the images
    RectTransform displayRect;

    const int gridCellSizeX = 550;                  // These two const set the default smallest size of the cells so we can base the resizing off of it
    const int gridCellSizeY = 750;

    protected UIMain UI;


    protected virtual void Start()
    {   // Instantiate each dictionary and find the grid and scroll rect.
        selectedPageMap = new Dictionary<int, Page>();
        displayedPages = new Dictionary<int, GameObject>();
        grid = GetComponentInChildren<GridLayoutGroup>();
        //scrollRect = GetComponentInChildren<ScrollRect>();
        displayRect = display.GetComponent<RectTransform>();
        UI = UIMain.instance;
        RegisterEvents();
    }

    protected virtual void RegisterEvents()
    {
        UI.documentClickEvent += DocumentClicked;
        UI.pageClickEvent += PageClicked;
        UI.escapeKeyDownEvent += EscapeKeyDown;
    }

    public void DocumentClicked(Document doc)
    {
        ClearDisplay();
        DisplayDocument(doc);
    }

    public virtual void PageClicked(Page page)
    {
        ClearDisplay();
        DisplayDocument(page.myDoc, page);
    }

    public void EscapeKeyDown()
    {
        ClearDisplay();
    }

    /// <summary>
    /// Called by UI click events to display the document of the page clicked.
    /// </summary>
    /// <param name="doc"></param>
    /// <param name="selectedPage"></param>
    public void DisplayDocument(Document doc, Page selectedPage)
    {   // Sends a document for dispaly to imageviewer. Adds a page for each page in the document pageMap.

        // First a list is initialized to temporarily contain all the pages within the document. 
        List<Page> tempList = new List<Page>();
        foreach (Page page in doc.pageMap.Values)
        {
            tempList.Add(page);
        }

        // The temporary list is sorted by position in the hierarchy, to ensure that everything displays in the correct order in the imageviewer. 
        tempList.Sort((x, y) => x.transform.GetSiblingIndex().CompareTo(y.transform.GetSiblingIndex()));

        // Each page is then added from the temporary list to the selectedPageMap and the displayedPages map.
        foreach (Page page in tempList)
        {
            AddPage(page);
        }
        StartCoroutine(SnapToSelectedPage(selectedPage));
    }

    /// <summary>
    /// Called by UI Click Events to display the document selected.
    /// </summary>
    /// <param name="doc"></param>
    /// <param name="selectedPage"></param>
    public void DisplayDocument(Document doc)
    {   // Sends a document for dispaly to imageviewer. Adds a page for each page in the document pageMap.

        // First a list is initialized to temporarily contain all the pages within the document. 
        List<Page> tempList = new List<Page>();
        foreach (Page page in doc.pageMap.Values)
        {
            tempList.Add(page);
        }

        // The temporary list is sorted by position in the hierarchy, to ensure that everything displays in the correct order in the imageviewer. 
        tempList.Sort((x, y) => x.transform.GetSiblingIndex().CompareTo(y.transform.GetSiblingIndex()));

        // Each page is then added from the temporary list to the selectedPageMap and the displayedPages map.
        foreach (Page page in tempList)
        {
            AddPage(page);
        }
    }

    IEnumerator SnapToSelectedPage(Page selectedPage)
    {   // Snaps the viewer to the image that corresponds to the currently selected page, 

        if (displayedPages.ContainsKey(selectedPage.ID))
        {
            // This component is required so that the method can wait for the scrollRect height to catch up properly since it scales 
            // dynamically based on how many pages are in the document you clicked on. 
            yield return new WaitForEndOfFrame();

            // The display map is converted to a temporary list so that the IndexOf function can be used to determine the page's position. 
            // Dictionaries are an indexless system of storage, which is why this is needed.
            List<GameObject> displayPageList = new List<GameObject>(displayedPages.Values);
            //focusPage = displayedPages[selectedPage.ID];

            //RectTransform focusRect = focusPage.GetComponent<RectTransform>();

            // Find the page's position relative to other pages by checking its index in the temporary list of all pages. 
            // Then find the value the content pane should move to by multiplying the page's position by the size of the pages in the viewer.
            // We subtract by the size of the pages so the content pane doesn't focus on the bottom of the selected page. 
            int pageOrder = displayPageList.IndexOf(displayedPages[selectedPage.ID]) + 1;
            float pagePosition = pageOrder * grid.cellSize.y - grid.cellSize.y;

            // Find the maximum positive/negative extent of the content pane.
            // Determine final position of content pane by subtracting or adding the maximum extent based on if the page is in the upper or lower half.
            float gridMax = displayRect.sizeDelta.y / 2;
            float targetPos = pagePosition >= 0 ? pagePosition - gridMax : pagePosition + gridMax;

            // Set the content pane's position using the above evaluation.
            displayRect.anchoredPosition = new Vector2(displayRect.anchoredPosition.x, targetPos);

            //displayRect.anchoredPosition = new Vector2(0, targetPos);
        }
        
    }

    /// <summary>
    /// Used when another page is selected or everything is de-selected to completely clear the Image Viewer and its associated dictionaries.
    /// </summary>
    public void ClearDisplay()
    {
        foreach (Page page in selectedPageMap.Values)
        {
            if(displayedPages.ContainsKey(page.ID))
            {
                Destroy(displayedPages[page.ID]);
            }
        }
        selectedPageMap.Clear();
        displayedPages.Clear();
    }

    /// <summary>
    /// Adds a Page object to the Image Viewer in the form of a gameObject with the image of the associated page.
    /// </summary>
    /// <param name="page"></param>
    void AddPage(Page page)
    {  // TODO Consider using item pooling for these to save resources.
        if (selectedPageMap.ContainsKey(page.ID) == false)
        {
            selectedPageMap.Add(page.ID, page);
            GameObject viewGO = (GameObject)Instantiate(pageViewPrefab, display); 
            viewGO.GetComponent<PageView>().UpdateImage(page.GetComponent<Image>().sprite);
            displayedPages.Add(page.ID, viewGO);
        }
    }

    /// <summary>
    /// Removes a Page object from the Image Viewer and destroys the associated gameObject.
    /// </summary>
    /// <param name="page"></param>
    void RemovePage(Page page)
    {
        if(selectedPageMap.ContainsKey(page.ID))
        {
            GameObject tempGO = displayedPages[page.ID];
            selectedPageMap.Remove(page.ID);
            displayedPages.Remove(page.ID);
            Destroy(tempGO);

        }
    }

    /// <summary>
    /// Modifies the size of each cell in the grid layout group based on the value of the slider that calls this method. 
    /// </summary>
    /// <param name="value"></param>
    public void UpdateImageSize(float value)
    {
        grid.cellSize = new Vector2(gridCellSizeX * value, gridCellSizeY * value);
        //scrollRect.verticalNormalizedPosition = 0.5f;    // Turned these off so the page will stay zoomed in and out on the same spot but can turn back on if needed.
        //scrollRect.horizontalNormalizedPosition = 0.5f;
    }
}
