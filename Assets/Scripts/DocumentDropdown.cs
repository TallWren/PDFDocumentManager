using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

public class DocumentDropdown : MonoBehaviour
{
    // Harder to pull these with a GetComponent request so these are assigned in the editor. 
    // GameObjects for the various dropdown menus.
    public GameObject typeMenuLeft, subTypeMenu1Left, subTypeMenu2Left;
    List<GameObject> leftTypeMenus;

    public Text docTypeText;            // Text component for displaying the document's current type.
    public Toggle needsPagesToggle;     // Toggle component for marking the document as needing more pages. 
    public Text pageCount;              // Text component for displaying the total page count of the document. 

    public Document selectedDocument;   // Contains what document the user has right clicked on.

    void Awake()
    {   // Adds all the dropdowns to their list for easy enabling and disabling.
        leftTypeMenus = new List<GameObject>();
        leftTypeMenus.Add(typeMenuLeft);
        leftTypeMenus.Add(subTypeMenu1Left);
        leftTypeMenus.Add(subTypeMenu2Left);
        
    }
    
    void Start()
    {
        RegisterEvents();
    }

    void RegisterEvents()
    {
        UIMain.instance.escapeKeyDownEvent += EscapeKeyDown;
    }

    public void EscapeKeyDown()
    {
        gameObject.SetActive(false);
    }

    public void SetSelectedDocType(string type)
    {   // Triggered by clicking one of the type dropdown buttons. Have to use a string because of Unity's UI restrictions. 
        UndoController.instance.LogUndo(selectedDocument, UndoType.DocType);
        selectedDocument.DocType = (DocumentType)System.Enum.Parse(typeof(DocumentType), type);
        UIMain.instance.SetFolderDisplaySaveNeeded();
        UpdateMenuInformation();
        ClearMenus();
        gameObject.SetActive(false);
    }

    public void SetDocNeedsPagesToggle(bool value)
    {   // Triggered by toggle on document dropdown menu to set whether document needs pages.
        UndoController.instance.LogUndo(selectedDocument, UndoType.MarkDoc);
        selectedDocument.needsPages = value;
        UIMain.instance.SetFolderDisplaySaveNeeded();
    }
    
    public void ActivateTypeMenu(int index)
    {
        ClearSubMenus();
        leftTypeMenus[index].SetActive(true);
    }

    public void DeactivateTypeMenu(int index)
    {
        leftTypeMenus[index].SetActive(false);
    }

    public void ClearMenus()
    {   // Turns all the dropdowns off.
        foreach (GameObject obj in leftTypeMenus)
        {
            obj.SetActive(false);
        }
    }

    public void UpdateMenuInformation()
    {
        docTypeText.text = selectedDocument.DocType.ToString();
        needsPagesToggle.isOn = selectedDocument.needsPages;
        pageCount.text = selectedDocument.pageMap.Count.ToString();
    }

    void ClearSubMenus()
    {   
        leftTypeMenus[1].SetActive(false);
        leftTypeMenus[2].SetActive(false);
    }

    public void DocumentRightClicked(Document doc)
    {
        // When a document is right clicked, this opens and controls the document dropdown menu.

        // Sets dropdown position to the mouse position but adjusted for the size of the document menu.
        gameObject.transform.position = new Vector3(Input.mousePosition.x + 70, Input.mousePosition.y - 90);

        // These checks determine if the dropdown is too close to a relevant screen edge. If it is, then the dropdown is 
        // force constrained back enough so it cannot appear off the screen. 
        if (gameObject.transform.position.x > Screen.currentResolution.width * .65f)
        {   // Right edge check.
            gameObject.transform.position = new Vector3(Screen.currentResolution.width * .65f, transform.position.y);
        }
        if (gameObject.transform.position.y < Screen.currentResolution.height * .17f)
        {   // Bottom edge check.
            gameObject.transform.position = new Vector3(transform.position.x, Screen.currentResolution.height * .17f);
        }

        // Update the dropdown's values based on currently selected document. 
        selectedDocument = doc;
        UpdateMenuInformation();

        // If the dropdown is inactive, activate it. 
        if (gameObject.activeSelf == false)
        {
            gameObject.SetActive(true);
            ClearMenus();
        }
    }
}
