using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

// The page class contains data on an individual page in the folder. 
public class Page : MonoBehaviour, IPointerExitHandler, IPointerEnterHandler
{
    public GameObject selection;        // Container object for selection prefab to sit on.
    public int scanNumber;              // Order the page was scanned in.
    public bool scanIncorrect = false;  // Boolean to determine if the page is scanned incorrectly. Set by the user.
    public bool isSelected = false;     // Boolean that marks whether this page is selected currently. 
    public bool isDraggedOver = false;  // Boolean that marks whether the page has another page dragged over it by the user. 

    public int currentOrder;            // Current order that page exists under a document, relative to other pages under the document. Not linked to scanNumber. 

    // A unique identifier for the page, utilized as a key in several dictionaries. Determined at runtime by collecting its Unity Instance ID which is always unique.
    public int ID                       
    {
        get { return _id; }
    }
    int _id;

    Text text;                          // Text box for the descriptive text under the page object. 
    public Image img;

    // This enum represents the type that the document this page belongs to has. It is a component used in determining the page's displayed text.
    public DocumentType DocType
    {
        get { return docType; }
        set
        {
            docType = value;
            RefreshDisplay();
        }
    }
    DocumentType docType;

    public Document myDoc;              // The document this page belongs to.
    ScrollWheel scroll;                 // A sub script that lets the user scroll over the page using the scroll wheel. 

    public int rotation = 0;            // Stores current rotation of the page.

    public bool IsCompare {
        get { return _isCompare; }
        set { _isCompare = value;  if (_isCompare == true) { img.color = Color.red; } else { img.color = Color.white; } }
    }
    bool _isCompare;

    void Awake()
    {   // Used to cache the text box and scroll wheel for later use. 
        text = GetComponentInChildren<Text>();
        
        scroll = GetComponent<ScrollWheel>();
        scroll.scroll = GameObject.Find("ThumbnailScroll").GetComponent<Scrollbar>();

        scroll.speed = 0.05f;
        RefreshDisplay();
    }
    
    public void InitializePage(Sprite sprite, int scanNo, DocumentType pageType)
    {   // Not-Constructor for a Page. Monobehaviors can't use constructors so this method will initialize the needed page variables. 
        // Rotational information not required on construction as this will always be the default value initially.
        scanNumber = scanNo;
        docType = pageType;

        img = GetComponent<Image>();
        img.sprite = sprite;
    }

    public static Page CreatePage(Sprite sprite, int scanNo, string id, DocumentType pageType)
    {   // Creates a new page and initializes it. Called from the XMLInterpreter. 
        GameObject tempPageGO = (GameObject)Instantiate(UIMain.instance.pagePrefab,UIMain.instance.folderDisplay.transform);
        Page tempPage = tempPageGO.GetComponent<Page>();
        tempPage.InitializePage(sprite, scanNo, pageType);
        tempPage._id = tempPage.GetInstanceID();

        if(pageType == DocumentType.InternalBarcode)
        {
            tempPageGO.SetActive(false);
            tempPageGO.transform.SetParent(UIMain.instance.mainCanvas.transform);
        }
        return tempPage;
    }

    public void Rotate(bool isRight)
    {
        Texture2D tex = img.sprite.texture;

        if (isRight)
        {
            tex = RotateTexture(tex, true);
            rotation += 90;
        }
        else
        {
            tex = RotateTexture(tex, false);
            rotation -= 90;
        }
        if(rotation >= 360 || rotation <= -360)
        {
            rotation = 0;
        }
        Sprite newSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(1f, 1f));

        img.sprite = newSprite;
    }

    Texture2D RotateTexture(Texture2D image, bool isRight)
    {
        Texture2D target = new Texture2D(image.height, image.width, image.format, false);    //flip image width<>height, as we rotated the image, it might be a rect. not a square image

        Color32[] pixels = image.GetPixels32(0);
        pixels = RotateTextureGrid(pixels, image.width, image.height, isRight);
        target.SetPixels32(pixels);
        target.Apply();

        //flip image width<>height, as we rotated the image, it might be a rect. not a square image

        return target;
    }


    Color32[] RotateTextureGrid(Color32[] tex, int wid, int hi, bool isRight)
    {
        Color32[] ret = new Color32[wid * hi];      //reminder we are flipping these in the target

        for (int y = 0; y < hi; y++)
        {
            for (int x = 0; x < wid; x++)
            {
                if(isRight == false)
                {
                    ret[(hi - 1) - y + x * hi] = tex[x + y * wid];         //juggle the pixels around CCW
                }
                else
                {
                    ret[y + (wid - 1 - x) * hi] = tex[x + y * wid];         //juggle the pixels around CW
                }
            }
        }
        return ret;
    }

    public void RefreshDisplay()
    {
        text.text = docType.ToString() + " " + scanNumber;
    }

    #region InputManagment

    public void PageClick()
    {   // Reports when the page is clicked to the UIMain script which determines what to do with the input.
        UIMain.instance.CloseDropdowns();
        UIMain.instance.PageWasClicked(this);
    }

    public bool IsSelected()
    {   // FIXME not sure I need this when I can use a GET/SET for the variable too.
        return isSelected;
    }

    public void Select()
    {   // A method so it is absolutely clear when a page is being selected or deselected.
        isSelected = true;
    }

    public void Deselect()
    {   // A method so it is absolutely clear when a page is being selected or deselected.
        isSelected = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {   // Utilized for dragging to determine if the user has dragged a page over this page. 
        isDraggedOver = UIMain.instance.CheckDrag(this, isDraggedOver);
    }
    
    public void OnDragPage()
    {   // While this page is being dragged, informs UIMain so it can do its own work. 
        UIMain.instance.OnDragPage(this);
    }

    public void EndDrag()
    {   // When the drag is ended, informs UIMain so it can do the work involved with putting the page down. 
        UIMain.instance.SetPage(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {   // Utilized for dragging to determine if the user has dragged a page over this page. 
        if (isDraggedOver)
        {
            isDraggedOver = false;
        }
    }

    public void PageRightClick()
    {   // Tells UIMain to open the page dropdown menu when this page is right clicked. 
        if(!Input.GetKey(KeyCode.LeftControl))
        {
            UIMain.instance.CloseDropdowns();
        }

        UIMain.instance.PageWasClicked(this);
        UIMain.instance.PageRightClicked(this);
    }

    public void RegisterWithFolder()
    {
        myDoc.myFolder.removalEvent += OnFolderRemoval;
    }

    void OnFolderRemoval()
    {
        Destroy(gameObject);
    }

    #endregion

}