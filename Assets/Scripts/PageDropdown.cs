using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

// Class controls the page dropdown menu that appears when pages are right clicked. 
// Works similarly to the document dropdown menu class but is different enough to warrant a seperate class for now.
public class PageDropdown : MonoBehaviour
{
    public Page selectedPage;
    public Text pageTypeText;
    public Text pageNoText;
    public Text pageRotation;
    public Text currentID;
    public Toggle scanIncorrectToggle;
    public List<Page> draggablePageList;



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

    public void UpdateMenuInformation()
    {   // Keeps the information displayed in the page dropdown menu up to date. 
        pageTypeText.text = selectedPage.DocType.ToString();
        pageNoText.text = selectedPage.scanNumber.ToString();

        scanIncorrectToggle.isOn = selectedPage.scanIncorrect;
        pageRotation.text = selectedPage.rotation.ToString();
        currentID.text = selectedPage.ID.ToString();
    }

    public void SetPageScanToggle(bool value)
    {   // Triggered by a UI Toggle, lets the user mark a page as scanned incorrectly.
        if(value != selectedPage.scanIncorrect)
        {
            UndoController.instance.LogUndo(draggablePageList, UndoType.MarkPage);
        }
        selectedPage.scanIncorrect = value;
        foreach (Page pg in draggablePageList)
        {
            pg.scanIncorrect = value;
        }
        UIMain.instance.SetFolderDisplaySaveNeeded();
    }

    public void PageRightClicked(Page page, List<Page> draggablePageList)
    {
        // When a page is right clicked, this opens and controls the page dropdown menu.

        // Sets dropdown position to the mouse position but adjusted for the size of the page menu.
        transform.position = new Vector3(Input.mousePosition.x + 70, Input.mousePosition.y - 66);
        if (gameObject.transform.position.x > Screen.currentResolution.width * .65f)
        {   // Right edge check
            gameObject.transform.position = new Vector3(Screen.currentResolution.width * .65f, transform.position.y);
        }
        if (gameObject.transform.position.y < Screen.currentResolution.height * .17f)
        {   // Bottom edge check.
            gameObject.transform.position = new Vector3(transform.position.x, Screen.currentResolution.height * .17f);
        }

        // Update the dropdown's values based on currently selected page. 
        selectedPage = page;
        this.draggablePageList = draggablePageList;
        UpdateMenuInformation();

        // If the dropdown is inactive, activate it. 
        if (gameObject.activeSelf == false)
        {
            gameObject.SetActive(true);
        }
    }
}
