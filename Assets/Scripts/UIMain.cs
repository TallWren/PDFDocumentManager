using UnityEngine;
using UnityEngine.UI;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System;

public class UIMain : MonoBehaviour
{ 
    public static UIMain instance;                          // Static instance of this class so it can be easily accessed by classes that only occasionally make use of the link.

    public GameObject pagePrefab;                           // Prefab gameObject of a Page for instantiation purposes. 
    public GameObject docPrefab;                            // Prefab gameObject of a Document for instantiation purposes.
    
    public Canvas mainCanvas;                               // Canvas that contains everything except the selection graphics and the Top Menu Bar.
    
    public ImageViewer imageViewer;                         // Controls the page viewer on the left side of the screen. 
    public GameObject folderDisplay;                        // The content pane gameObject. Used to parent and unparent pages from it so they can be dragged around. 
    //public XMLInterpreter interpreter;                      // -- MIGHT BE ABLE TO REMOVE THIS IF LOADING FUNCTIONALITY IS REMOVED FROM UIMAIN -- \\
    public DocumentDropdown docDropdown;                    // Controls dropdown menu for documents.
    public PageDropdown pageDropdown;                       // Controls dropdown menu for pages.
    public GameObject messageBox;                           // Controls the message box used to deliver text messages to the user. 
    public Text currentFolderDisplayText;                   // Text for the top bar folder name display. Informing the user as to which folder they are currently working on, 
                                                            // as well as whether it needs to be saved or not.

    Text messageBoxText;                                    // The text contained in the message box.
    
    GridLayoutGroup grid;                                   // Controls the thumbnail grid object for purposes of resizing thumbnails and the drag and drop UI as well as other minor uses.
    const int gridCellSizeX = 125;                          // Default grid cell sizes. Cannot be changed as it is a reference point for the scaling functionality so the size of the thumbnails
    const int gridCellSizeY = 100;                          // can always return to their default sizes.

    public GameObject viewport;                             // Used to temporarily set the dragged page to a different parent so it can be moved.
    public GameObject dummyPagePrefab;                      // A prefab for the dummy page object that fills the hole left by the dragged page. 
    GameObject dummyPage;                                   // Object for the currently existing dummy page.

    public List<Page> draggablePageList = new List<Page>(); // List containing all the pages that are being dragged so they can all be acted on at the same time. 

    Page draggedPage;                                       // Page object that contains the currently dragged page. 
    Page overPage;                                          // Page object stores page that dragged page is being held over. 
    int draggedPageOrder;                                   // Page's position/order in the document that the dragged page came from. 
    bool isDragging;                                        // Flag for whether a drag has been started or not. Used to initialize elements of the drag functionality such as creation of a dummy page.
    Document overDocument;                                  // The document that the dragged page is currently over. 
    Document compareDoc;

    public List<DocumentIcon> iconList;                            // List of all icons and their associated document types.

    public bool folderSaved = true;                         // FIXME Ugh WTF IS THIS DOING HERE REFACTOR YOUR SHIT CODE | Also this is only defaulted to true for now because I don't save the document when it's loaded in. Yet.

    SelectionManager selection;

    public event Action<Document> documentClickEvent;       // Event for when a document is clicked by the left mouse button.
    public event Action<Page> pageClickEvent;               // Event for when a page is clicked by the left mouse button.
    public event Action escapeKeyDownEvent;                 // Event for when the escape key is pressed.
    public event Action<Document> documentCompared;         // Event for when a document is to be compared with.
    public event Action<Page> pageCompared;                 // Event for when a page is to be compared with.

    #region Initilization

    void Awake()
    {
        if(instance)
        {
            Destroy(gameObject);
        }
        else
        {
            instance = this;
        }
    }

    void Start()
    {
        AppController.state = AppState.Default;
        grid = instance.folderDisplay.GetComponent<GridLayoutGroup>();

        selection = GetComponent<SelectionManager>();
        messageBoxText = messageBox.GetComponent<Text>();
        currentFolderDisplayText.text = "";
        folderSaved = true;
        //interpreter.GetFolderFromServer();
    }

    void Update()
    {   // Runs each frame. Currently only checks if the user has pressed Escape so everything can be cancelled out of. 
        if(AppController.state != AppState.Processing)
        {
            if (Input.GetKeyUp(KeyCode.Escape))
            {
                if (escapeKeyDownEvent != null)
                {
                    escapeKeyDownEvent();
                }
                else
                {
                    Debug.LogError("Issue with EscapeKeyDownEvent -- Is Null");
                }

                if (isDragging)
                {
                    overPage = null;
                    SetPage(draggedPage);
                }

                CloseMessageBox();
            }
        }
    }
    
    #endregion

    #region ClickHandlers

    public void DocumentWasClicked(Document doc)
    {   // When a document is left clicked, the Image Viewer is cleared and the clicked document is sent to replace what was displayed there. 
        //Additionally each page within the document is selected for manipulation. Previous selections are cleared.

        if(documentClickEvent != null)
        {
            documentClickEvent(doc);
        }
        else
        {
            Debug.LogError("Issue with DocumentClickEvent -- Is Null");
        }

        imageViewer.ClearDisplay();
        imageViewer.DisplayDocument(doc, selection.lastSelectedPage);

    }

    public void DocumentRightClicked(Document doc)
    {
        docDropdown.DocumentRightClicked(doc);
    }


    public void CollapseDocument(Document doc)
    {   // Hides or Unhides all pages associated with a document. Expands or collapses the document based on its current status by setting the page gameobjects to active or inactive. 
        // Consider a rename to be more clear. Also icon needs to be changed when this occurs. 

        foreach (Page page in doc.pageMap.Values)
        {
            page.gameObject.SetActive(!doc.Expanded);
        }
        doc.Expanded = !doc.Expanded;
    }

    public void PageRightClicked(Page page)
    {
        pageDropdown.PageRightClicked(page, draggablePageList);
    }


    public void PageWasClicked(Page page)
    {   // Checks inputs from user after left mouse click detected.
        if(pageClickEvent != null)
        {
            pageClickEvent(page);
        }
        else
        {
            Debug.LogError("Issue with PageClickEvent-- Is Null");
        }
    }
    #endregion
    
    #region Dragging

    public void OnDragPage(Page page)
    {
        if(page.isSelected == false) { PageWasClicked(page); }

        if(overPage == page)
        {
            selection.HideSelectorRod();
            overPage = null;
        }
        
        if(draggedPage == false) { draggedPage = page; }
        
        if (isDragging == false)
        {
            UndoController.instance.LogUndo(draggablePageList, UndoType.MovePage);
            dummyPage = (GameObject)Instantiate(dummyPagePrefab, instance.folderDisplay.transform);
            draggedPageOrder = page.transform.GetSiblingIndex();
            dummyPage.transform.SetSiblingIndex(page.transform.GetSiblingIndex());
            page.transform.SetParent(instance.viewport.transform);
            page.transform.SetAsFirstSibling();

            if(draggablePageList.Count > 1)
            {
                foreach (Page pg in draggablePageList)
                {
                    pg.gameObject.transform.SetParent(page.gameObject.transform);
                }
            }
            isDragging = true;
        }
        
        if(overDocument != null)
        {
            selection.HideSelectorRod();
            overDocument.gameObject.GetComponentInChildren<Image>().color = Color.cyan;
        }
        else if (overPage != null)
        {
            selection.HideSelectorRod();

            if (page.transform.position.x > overPage.transform.position.x)
            { 
                selection.PlaceSelectorRod(new Vector2(overPage.transform.position.x + grid.cellSize.x / 2, overPage.transform.position.y));
            }
            else
            {
                selection.PlaceSelectorRod(new Vector2(overPage.transform.position.x - grid.cellSize.x / 2, overPage.transform.position.y));
            }
        }
        page.transform.position = Input.mousePosition;
    }

    public void SetPage(Page page)
    {
        if (dummyPage) {  Destroy(dummyPage); }

        if(overDocument != null)
        {
            SetOverDocument(page);
        }
        else if(overPage != null)
        {
            SetOverPage(page);
        }
        else
        {
            ResetPage(page);
        }

        isDragging = false;
        if(grid == false)
        {
            grid = folderDisplay.GetComponent<GridLayoutGroup>();
        }
        grid.spacing =grid.spacing == new Vector2(grid.spacing.x,100f) ? new Vector2(grid.spacing.x, 100.000000001f) : new Vector2(grid.spacing.x, 100);
        if(overDocument != null)
        {
            overDocument.gameObject.GetComponentInChildren<Image>().color = Color.white;
            overDocument = null;
        }
        draggedPage = null;
        overPage = null;
        selection.HideSelectorRod();
        SetFolderDisplaySaveNeeded();

    }

    void ResetPage(Page page)
    {
        UndoController.instance.DiscardUndo();
        page.transform.SetParent(instance.folderDisplay.transform);
        page.transform.SetSiblingIndex(draggedPageOrder);
        for (int i = 1; i < draggablePageList.Count; i++)
        {
            if (draggablePageList.Count == 0)
            {
                break;
            }

            draggablePageList[i].transform.SetParent(instance.folderDisplay.transform);
            draggablePageList[i].transform.SetSiblingIndex(draggedPageOrder + i);

        }
    }

    void SetOverPage(Page page)
    {
        page.transform.SetParent(instance.folderDisplay.transform);

        foreach (Page pg in draggablePageList)
        {
            if (pg.myDoc != overPage.myDoc)
            {
                Document tempDoc = pg.myDoc;
                overPage.myDoc.SwapPage(pg, tempDoc);
                tempDoc.RefreshPageOrder();
            }
            overPage.myDoc.RefreshPageOrder();
        }

        if (page.transform.position.x > overPage.transform.position.x)
        {
            int targetPos = overPage.transform.GetSiblingIndex();
            page.transform.SetSiblingIndex(targetPos);
            overPage.transform.SetSiblingIndex(targetPos);
            int count = 1;
            foreach (Page pg in draggablePageList)
            {
                pg.transform.SetParent(instance.folderDisplay.transform);
                pg.transform.SetSiblingIndex(targetPos + count);
                count++;
            }
        }
        else
        {
            int targetPos = overPage.transform.GetSiblingIndex();
            page.transform.SetSiblingIndex(targetPos);

            int count = 1;
            foreach (Page pg in draggablePageList)
            {
                pg.transform.SetParent(instance.folderDisplay.transform);
                pg.transform.SetSiblingIndex(targetPos + count);
                count++;
            }
            overPage.transform.SetSiblingIndex(targetPos + count - 1);
        }

        page.myDoc.RefreshPageOrder(page);
    }

    void SetOverDocument(Page page)
    {
        if (overDocument != page.myDoc)
        {
            overDocument.SwapPage(page, page.myDoc);
            foreach (Page pg in draggablePageList)
            {
                overDocument.SwapPage(pg, pg.myDoc);
            }
        }

        page.transform.SetParent(instance.folderDisplay.transform);
        int targetPos = overDocument.transform.GetSiblingIndex();
        page.transform.SetSiblingIndex(targetPos + 1);

        if (draggablePageList.Count > 1)
        {
            if (page.currentOrder > draggablePageList[0].currentOrder)
            {
                draggablePageList.Reverse();
            }

            foreach (Page pg in draggablePageList)
            {
                pg.transform.SetParent(instance.folderDisplay.transform);
                pg.transform.SetSiblingIndex(targetPos + 1);
            }
        }

        page.myDoc.RefreshPageOrder(page);

    }

    public bool CheckDrag(Page page, bool isDraggedOver)
    {

        if(isDragging)
        {
            overPage = page;
            return true;
        }
        else
        {
            return false;
        }
    }

    #endregion

    public void RegisterWithFolder()
    {
        Folder.activeFolder.removalEvent += OnFolderRemoval;
        selection.RegisterWithFolder();
    }

    public RectTransform thumbnailViewer;
    public RectTransform pdfViewer;
    public RectTransform thumbScroll;
    public RectTransform viewScroll;
    public RectTransform pdfViewerTwo;
    public RectTransform viewTwoScroll;
    public RectTransform thumbnailCollider;

    Vector2 TmbViewDefaultPos = new Vector2(320f, -14.192f);
    Vector2 TmbViewComparePos = new Vector2(-20f, -271f);
    Vector2 TmbViewDefaultSize = new Vector2(630f, 690.38f);
    Vector2 TmbViewCompareSize = new Vector2(1310f, 177f);

    Vector2 TmbScrollDefaultPos = new Vector2(655f, -13.94f);
    Vector2 TmbScrollComparePos = new Vector2(655f, -270.94f);
    Vector2 TmbScrollDefaultSize = new Vector2(40f, 690.88f);
    Vector2 TmbScrollCompareSize = new Vector2(40f, 176.88f);

    Vector2 PDFViewDefaultPos = new Vector2(-320f, -14.192f);
    Vector2 PDFViewComparePos = new Vector2(-320f, 74f);
    Vector2 PDFViewDefaultSize = new Vector2(630f, 690.38f);
    Vector2 PDFViewCompareSize = new Vector2(630f, 513f);

    Vector2 PDFScrollDefaultPos = new Vector2(-655f, -14.18f);
    Vector2 PDFScrollComparePos = new Vector2(-655f, 74f);
    Vector2 PDFScrollDefaultSize = new Vector2(40f, 690.38f);
    Vector2 PDFScrollCompareSize = new Vector2(40f, 513f);

    bool isComparing = false;

    public void Compare()
    {
        if (selection.lastSelectedPage != null)
        {
            if (isComparing == false)
            {
                SwitchUIToCompare();
                if(pageCompared != null)
                {
                    pageCompared(selection.lastSelectedPage);
                }
                SetCompare(selection.lastSelectedPage.myDoc);
                AppController.state = AppState.Compare;
                isComparing = true;
            }
            else
            {

                ClearCompare();
                SwitchUIToRegular();
                AppController.state = AppState.Default;
                isComparing = false;

            }
        }
    }

    public void SetCompare(Document doc)
    {
        compareDoc = doc;
        compareDoc.isCompare = true;
        foreach (Page pg in compareDoc.pageMap.Values)
        {
            pg.IsCompare = true;
        }
    }

    public void ClearCompare()
    {
        if (compareDoc != null)
        {
            foreach (Page pg in compareDoc.pageMap.Values)
            {
                pg.IsCompare = false;
            }
            compareDoc.isCompare = false;
            compareDoc = null;
        }
    }

    void SwitchUIToCompare()
    {
        thumbnailViewer.localPosition = TmbViewComparePos;
        pdfViewer.localPosition = PDFViewComparePos;
        thumbScroll.localPosition = TmbScrollComparePos;
        viewScroll.localPosition = PDFScrollComparePos;
        pdfViewerTwo.gameObject.SetActive(true);
        viewTwoScroll.gameObject.SetActive(true);
        thumbnailCollider.localPosition = TmbViewComparePos;

        thumbnailViewer.sizeDelta = TmbViewCompareSize;
        pdfViewer.sizeDelta = PDFViewCompareSize;
        thumbScroll.sizeDelta = TmbScrollCompareSize;
        viewScroll.sizeDelta = PDFScrollCompareSize;
        thumbnailCollider.sizeDelta = TmbViewCompareSize;
    }

    void SwitchUIToRegular()
    {
        thumbnailViewer.localPosition = TmbViewDefaultPos;
        pdfViewer.localPosition = PDFViewDefaultPos;
        thumbScroll.localPosition = TmbScrollDefaultPos;
        viewScroll.localPosition = PDFScrollDefaultPos;
        pdfViewerTwo.gameObject.SetActive(false);
        viewTwoScroll.gameObject.SetActive(false);
        thumbnailCollider.localPosition = TmbViewDefaultPos;

        thumbnailViewer.sizeDelta = TmbViewDefaultSize;
        pdfViewer.sizeDelta = PDFViewDefaultSize;
        thumbScroll.sizeDelta = TmbScrollDefaultSize;
        viewScroll.sizeDelta = PDFScrollDefaultSize;
        thumbnailCollider.sizeDelta = TmbViewDefaultSize;
    }

    // ------------------------------------------ CONSIDER MOVING LOAD FUNCTIONALITY TO XML INTERPRETER CLASS OR ITS OWN CLASS ------------------------------------------ \\

    void OnFolderRemoval()
    {
        draggablePageList.Clear();
    }

    public GameObject fileListItemPrefab;
    public Transform loadFileList;
    public GameObject loadPrompt;
    string selectedFilename;
    public Text selectedFileText;
    
    public void DisplayLoadMenu()
    {
        if(loadPrompt.activeSelf == true)
        {
            loadPrompt.SetActive(false);
            ClearLoadFolder();
            return;
        }

        // Get list of files in save location.
        loadPrompt.SetActive(true);
        string directoryPath = Application.streamingAssetsPath;

        DirectoryInfo saveDir = new DirectoryInfo(directoryPath);
        FileInfo[] saveGames = saveDir.GetFiles().Where(f => f.Extension == ".xml").ToArray();
        // Build file list by instantiating fileListItemPrefab.

        foreach (FileInfo file in saveGames)
        {
            GameObject go = Instantiate(fileListItemPrefab);
            go.transform.SetParent(loadFileList);

            // file contains full directory path i.e. "C:\Users\UserName\....\ProjectName\Saves\SaveFileName.sav"
            // Path.GetFileName(file) will return "SaveFileName.sav"
            // Path.GetFileNameWithoutExtention will return "SaveFileName"
            
            go.GetComponentInChildren<Text>().text = Path.GetFileNameWithoutExtension(file.FullName);
        }
    }

    void ClearLoadFolder()
    {
        foreach (Transform obj in loadFileList)
        {
            Destroy(obj.gameObject);
        }
    }

    public void LoadFolder()
    {
        loadPrompt.SetActive(false);
        ClearLoadFolder();

        //interpreter.LoadFolder(selectedFilename);
    }

    // ------------------------------------------ CONSIDER MOVING LOAD FUNCTIONALITY TO XML INTERPRETER CLASS OR ITS OWN CLASS ------------------------------------------ \\

    public void UpdateFolderDisplayName()
    {
        currentFolderDisplayText.text = Folder.activeFolder.name;
    }

    public void SetFolderDisplaySaveNeeded()
    {
        if(folderSaved == true)
        {
            folderSaved = false;
            currentFolderDisplayText.text = currentFolderDisplayText.text + "*";
        }
    }

    public void SetFolderDisplaySaved()
    {
        if (folderSaved == false)
        {
            folderSaved = true;
            currentFolderDisplayText.text = Folder.activeFolder.name;
        }

    }

    public void SetSelectedFileName(string str)
    {
        selectedFilename = str;
        selectedFileText.text = selectedFilename;
    }

    public void DisplayMessage(string str)
    {
        messageBoxText.text = str;
        messageBox.SetActive(true);
    }

    public void CloseMessageBox()
    {
        messageBox.SetActive(false);
        loadPrompt.SetActive(false);
        ClearLoadFolder();
    }

    public void QuitApplication()
    {   // TODO Add prompt window to ask if they really want to quit as well as save their work.
        Application.Quit();
    }

    public void RotatePages(bool isRight)
    {
        UndoController.instance.LogUndo(draggablePageList, UndoType.RotatePage);
        foreach (Page pg in draggablePageList)
        {
            pg.Rotate(isRight);
        }
        pageDropdown.UpdateMenuInformation();
        imageViewer.ClearDisplay();
        imageViewer.DisplayDocument(selection.lastSelectedPage.myDoc, selection.lastSelectedPage);
        SetFolderDisplaySaveNeeded();
    }

    public void ResizeThumbnails(float value)
    {
        grid.cellSize = new Vector2(gridCellSizeX * value, gridCellSizeY * value);
        selection.UpdateSelectionSize(value);
    }

    public void CloseDropdowns()
    {
        docDropdown.gameObject.SetActive(false);
        pageDropdown.EscapeKeyDown();
    }

    public void DragOverDocument(Document overDoc)
    {
        if(isDragging)
        {
            overDocument = overDoc;
        }
    }

    public Sprite[] RequestIcon(DocumentType type)
    {
        Sprite[] sprites = new Sprite[2];
        foreach (DocumentIcon icons in iconList)
        {
            if(type == icons.type)
            {
                sprites[0] = icons.iconBaseSprite;
                sprites[1] = icons.iconSprite;
            }
        }
        return sprites;
    }

    [System.Serializable]
    public struct DocumentIcon
    {
        public DocumentType type;
        public Sprite iconSprite;
        public Sprite iconBaseSprite;
    }

}
