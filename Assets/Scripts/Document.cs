using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using System.Linq;

// Enum of all possible different document types. 
public enum DocumentType {  AssignmentOfDeedOfTrust, Bankruptcy, DeedOfTrust, PowerOfAttorney, GrantDeed, LifeSaversAssignment,
                            LifeSaversGrantDeed, LifeSaversMembershipAgreement, LifeSaversOther, LifeSaversQualifiedWrittenRequestOther,
                            NotRelevant,NoticeOfDefault, NoticeOfRescission, NoticeOfTrusteesSale,Reconveyance,SubstitutionOfTrustee,
                            TrusteesDeedUponSale, DocumentFluff, InternalBarcode, U
                         }
/// <summary>
/// Object stores data related to documents contained in a specific folder. 
/// </summary>
[System.Serializable]
public class Document : MonoBehaviour, IPointerExitHandler, IPointerEnterHandler
{   
    public Dictionary<int, Page> pageMap;   // Value: Pages associated with this document. Key: Page IDs.

    // ID is a unique identifier that combines the Folder ID with the positional order of the document. 
    public string ID { get { return _id; } }
    string _id;

    // Positional order of the document within the folder. 
    public int Order { get { return _order; } set { _order = value; } } // FIXME Consider having more logic within setting the document order, such as checking the order of nearby documents and adjusting position.  
    int _order;

    // The type of the document. Changing the docType also fetches the new appropriate icon and updates the text.
    public DocumentType DocType {
        get {   return docType; }
        set {   docType = value;
                RequestDocumentIcons();
                UpdatePageTypes();
                RefreshDisplay();
        }
    }
    DocumentType docType;

    public bool isCompare = false;
    public bool needsPages = false;  // Determines if the document is missing pages. Set by the user in the document dropdown menu.
    public bool Expanded            // Determines if the document's pages are collapsed or expanded. Setting this boolean also refreshes the document dispaly so the icon can change.
    {
        get {   return expanded; }
        set {
                expanded = value;
                RefreshDisplay();
            }
    }
    bool expanded = true;
    
    Text text;                          // Controls the attached Text gameobject to display name information.
    Image documentImage;               // Stores image component of document for dispalying of appropriate icons. 
    Sprite baseIcon;                  // Document Icon for non-collapsed version.
    Sprite collapsedIcon;            // Document Icon for collapsed version. 

    public Folder myFolder;

    public void InitializeDocument(Dictionary<int,Page> pages, DocumentType type, string identifier, int docOrder)
    {   // This method fulfills the role of a constructor, as classes that extend monobehavior cannot have constructors. 
        documentImage = gameObject.GetComponent<Image>();
        docType = type;
        _id = identifier + " " + docOrder;
        _order = docOrder;
        RequestDocumentIcons();

    }

    public static Document CreateDocument(Dictionary<int, Page> pages, DocumentType type, string identifier, int docOrder)
    {   // Called by the XMLInterpreter when first reading the XML/PDF and a new document is needed in the thumbnail display.
        GameObject tempDocGO = (GameObject)Instantiate(UIMain.instance.docPrefab, UIMain.instance.folderDisplay.transform);
        Document tempDoc = tempDocGO.GetComponent<Document>();
        tempDoc.InitializeDocument(pages, type, identifier, docOrder);
        if(type == DocumentType.InternalBarcode)
        {
            tempDocGO.SetActive(false);
            tempDocGO.transform.SetParent(UIMain.instance.mainCanvas.transform);
        }
        return tempDoc;
    }

    public void UpdatePageMap(Dictionary<int,Page> pageM)
    {   // FIXME this function feels slightly unneeded, but it was the only way I could get the page dictionary from the XMLInterpreter to map to the dictionary in the Document object on instantiation. 
        foreach (Page pages in pageM.Values)
        {   
            pageMap.Add(pages.ID, pages);
            pages.myDoc = this;
            pages.RefreshDisplay();
        }
    }

    /// <summary>
    /// Sorts all pages associated with the document by their position. 
    /// </summary>
    /// <param name="page"></param>
    public void RefreshPageOrder(Page page)
    {   // Sorts the pages associated with this document by their positions in the hierarchy. Then shifts their order variable so they can be arranged properly under the document.  
        List<Page> pageList = new List<Page>(pageMap.Values);
        pageList.Sort((x, y) => x.transform.GetSiblingIndex().CompareTo(y.transform.GetSiblingIndex()));
        int i = 1;
        for (int x = 0; x < pageList.Count ; x++)
        { 
            pageList[x].currentOrder = i;
            i++;
        }
        page.RefreshDisplay();
    }

    public void RefreshPageOrder()
    {   // Sorts the pages associated with this document by their positions in the hierarchy. Then shifts their order variable so they can be arranged properly under the document.  
        List<Page> pageList = new List<Page>(pageMap.Values);
        pageList.Sort((x, y) => x.transform.GetSiblingIndex().CompareTo(y.transform.GetSiblingIndex()));
        int i = 1;
        for (int x = 0; x < pageList.Count; x++)
        {
            pageList[x].currentOrder = i;
            i++;
        }
    }

    public void AddPage(Page page)
    {
        if (pageMap.ContainsKey(page.ID) == false)
        {
            pageMap.Add(page.ID, page);
            page.myDoc = this;
            page.DocType = docType;
        }
    }

    void UpdatePageTypes()
    {
        foreach (Page pg in pageMap.Values)
        {
            pg.DocType = DocType;
        }
    }

    /// <summary>
    /// Moves a page from another document to this one and updates both of their page dictionaries.
    /// </summary>
    /// <param name="page"></param>
    /// <param name="originalDoc"></param>
    public void SwapPage(Page page, Document originalDoc)
    {
        if(originalDoc.pageMap.ContainsKey(page.ID))
        {
            if (pageMap.ContainsKey(page.ID) == false)
            {
                originalDoc.pageMap.Remove(page.ID);
                if(AppController.state == AppState.Compare) { page.IsCompare = isCompare; }
                AddPage(page);
            }
        }
        else
        {
            Debug.LogError("Original Document does not contain pageID: " + page.ID + " in pagemap!");
        }
    }

    /// <summary>
    /// Ask for appropriate icons based on current document type. 
    /// </summary>
    void RequestDocumentIcons()
    {   
        Sprite[] tempSprites = new Sprite[2];
        tempSprites = UIMain.instance.RequestIcon(docType);
        baseIcon = tempSprites[0];
        collapsedIcon = tempSprites[1];
        RefreshDisplay();

    }

    void Awake()
    {
        expanded = true;
        text = GetComponentInChildren<Text>();
        pageMap = new Dictionary<int, Page>();
    }

    void Start()
    {
        RefreshDisplay();
    }

    void RefreshDisplay()
    {   // Refresh the document image and text with updated information.
        text.text = docType.ToString() + " " + Order;
        documentImage.sprite = expanded == true ? baseIcon : collapsedIcon;
    }

    public void LeftClick()
    {   // When you left click on a Document, any open menu closes and each page attached to this document highlights. 
        UIMain.instance.CloseDropdowns();
        UIMain.instance.DocumentWasClicked(this);

    }

    public void RightClick()
    {   // Right clicking the document opens the document dropdown menu.
        UIMain.instance.CloseDropdowns();
        UIMain.instance.DocumentRightClicked(this);

    }

    public void OnPointerEnter(PointerEventData eventData)
    {   // Utilized for dragging to determine if the user has dragged a page over the document. 
        UIMain.instance.DragOverDocument(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {   // Utilized for dragging to determine if the user has dragged a page over the document. 
        gameObject.GetComponentInChildren<Image>().color = Color.white;
        UIMain.instance.DragOverDocument(null);
    }

    public void RegisterWithFolder()
    {
        myFolder.removalEvent += OnFolderRemoval;
    }

    void OnFolderRemoval()
    {
        Destroy(gameObject);
    }
}
