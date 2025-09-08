using UnityEngine;
using System.Collections.Generic;

public enum UndoType { MovePage, MarkPage, RotatePage, DocType, MarkDoc }
public class UndoController : MonoBehaviour
{
    Stack<UserAction> undoStack;
    Stack<UserAction> redoStack;

    public static UndoController instance;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }

        undoStack = new Stack<UserAction>();
        redoStack = new Stack<UserAction>();
    }

    #region LogEvents
    public void LogUndo(List<Page> pageList, UndoType uType)
    {
        List<GameObject> tempGOList = new List<GameObject>();
        Document[] tempDocArray = new Document[pageList.Count];
        int[] valueArray = new int[pageList.Count];
        for (int i = 0; i < pageList.Count; i++)
        {
            tempGOList.Add(pageList[i].gameObject);
            tempDocArray[i] = pageList[i].myDoc;
            valueArray[i] = pageList[i].currentOrder;
        }
        redoStack.Clear();
        LogUndo(tempGOList.ToArray(), uType, tempDocArray, valueArray);
    }

    public void LogUndo(Document doc, UndoType uType)
    {
        Document[] docArray = new Document[1];
        docArray[0] = doc;
        redoStack.Clear();
        LogUndo(docArray, uType, doc.DocType);
    }

    public void LogUndo(GameObject[] objs, UndoType uType, Document[] docs, int[] numValue)
    {
        undoStack.Push(new UserAction(objs, uType, numValue, docs));
    }

    public void LogUndo(Document[] documents, UndoType uType, DocumentType docType)
    {
        undoStack.Push(new UserAction(documents, uType, docType));
    }

    public void LogRedo(GameObject[] objs, UndoType uType, Document[] docs, int[] numValue)
    {
        foreach (int val in numValue)
        {
            //Debug.Log("Logging redo for page at: " + val);
        }
        redoStack.Push(new UserAction(objs, uType, numValue, docs));
    }

    public void LogRedo(Document[] documents, UndoType uType, DocumentType docType)
    {
        redoStack.Push(new UserAction(documents, uType, docType));
    }
    #endregion

    public void Undo()
    {
        UIMain.instance.CloseDropdowns();
        if (undoStack.Count < 1)
        {
            return;
        }
        UserAction tempAction = undoStack.Pop();

        switch (tempAction.undoType)
        {
            case UndoType.DocType:
                RevertDocType(tempAction, true);
                break;
            case UndoType.MarkDoc:
                RevertMarkDoc(tempAction, true);
                break;
            case UndoType.MarkPage:
                RevertMarkPage(tempAction, true);
                break;
            case UndoType.MovePage:
                RevertMovePage(tempAction, true);
                break;
            case UndoType.RotatePage:
                RevertRotatePage(tempAction, true);
                break;
        }

    }

    public void Redo()
    {
        UIMain.instance.CloseDropdowns();
        if (redoStack.Count < 1)
        {
            return;
        }
        UserAction tempAction = redoStack.Pop();
        switch (tempAction.undoType)
        {
            case UndoType.DocType:
                RevertDocType(tempAction, false);
                break;
            case UndoType.MarkDoc:
                RevertMarkDoc(tempAction, false);
                break;
            case UndoType.MarkPage:
                RevertMarkPage(tempAction, false);
                break;
            case UndoType.MovePage:
                RevertMovePage(tempAction, false);
                break;
            case UndoType.RotatePage:
                RevertRotatePage(tempAction, false);
                break;

        }
    }

    public void DiscardUndo()
    {
        undoStack.Pop();
    }

    public void DiscardRedo()
    {
        redoStack.Pop();
    }

    void RevertDocType(UserAction action, bool isUndo)
    {
        if (isUndo)
        {
            LogRedo(action.documents, action.undoType, action.documents[0].DocType);
        }
        else
        {
            LogUndo(action.documents, action.undoType, action.documents[0].DocType);
        }

        action.documents[0].DocType = action.docType;
    }

    void RevertMarkDoc(UserAction action, bool isUndo)
    {
        if (isUndo)
        {
            LogRedo(action.documents, action.undoType, action.docType);
        }
        else
        {
            LogUndo(action.documents, action.undoType, action.docType);
        }

        action.documents[0].needsPages = !action.documents[0].needsPages;
    }

    void RevertMarkPage(UserAction action, bool isUndo)
    {
        if (isUndo)
        {
            LogRedo(action.objectList, action.undoType, action.documents, null);
        }
        else
        {
            LogUndo(action.objectList, action.undoType, action.documents, null);
        }

        foreach (GameObject obj in action.objectList)
        {
            Page pg = obj.GetComponent<Page>();
            pg.scanIncorrect = !pg.scanIncorrect;
        }
    }

    void RevertMovePage(UserAction action, bool isUndo)
    {
        List<Page> pageList = new List<Page>();
        foreach (GameObject GO in action.objectList)
        {
            pageList.Add(GO.GetComponent<Page>());
        }

        Document[] docList = new Document[action.objectList.Length];
        int[] pageIndexes = new int[action.objectList.Length];
        for (int i = 0; i < action.objectList.Length; i++)
        {
            pageIndexes[i] = pageList[i].currentOrder;
            docList[i] = pageList[i].myDoc;
        }

        if (isUndo)
        {
            LogRedo(action.objectList, action.undoType, docList, pageIndexes);
        }
        else
        {
            LogUndo(action.objectList, action.undoType, docList, pageIndexes);
        }

        foreach (Page pg in pageList)
        {
            pg.transform.SetParent(UIMain.instance.mainCanvas.transform);
            pg.myDoc.RefreshPageOrder();
        }
        for (int i = 0; i < pageList.Count; i++)
        {
            Document tempDoc = pageList[i].myDoc;

            if (tempDoc != action.documents[i])
            {
                action.documents[i].SwapPage(pageList[i], tempDoc);
                tempDoc.RefreshPageOrder();
            }

            int targetPos;
            foreach (Page pg in pageList[i].myDoc.pageMap.Values)
            {
                if (pg.currentOrder == action.numValue[i])
                {
                    targetPos = pg.transform.GetSiblingIndex();

                    pageList[i].transform.SetParent(UIMain.instance.folderDisplay.transform);
                    pageList[i].gameObject.transform.SetSiblingIndex(targetPos);
                    pageList[i].myDoc.RefreshPageOrder();
                    break;
                }
            }

        }
    }

    void RevertRotatePage(UserAction action, bool isUndo)
    {
        List<Page> pageList = new List<Page>();
        foreach (GameObject GO in action.objectList)
        {
            pageList.Add(GO.GetComponent<Page>());
        }

        int[] pageRotations = new int[action.objectList.Length];
        for (int i = 0; i < action.objectList.Length; i++)
        {
            pageRotations[i] = pageList[i].rotation;
        }

        if (isUndo)
        {
            LogRedo(action.objectList, action.undoType, action.documents, pageRotations);
        }
        else
        {
            LogUndo(action.objectList, action.undoType, action.documents, pageRotations);
        }

        for (int i = 0; i < pageList.Count; i++)
        {
            int myRot = pageList[i].rotation;
            int oldRot = action.numValue[i];

            if (myRot == 270 && oldRot == 0)
            {
                pageList[i].Rotate(true);
            }
            else if (myRot > oldRot)
            {
                pageList[i].Rotate(false);
            }
            else
            {
                pageList[i].Rotate(true);
            }
        }
    }

}

public class UserAction
{   // CONSIDER ADDING INTERNAL PAGE/DOCUMENT LIST SO WE CAN AVOID SO MANY GETCOMPONENT CALLS
    public GameObject[] objectList;
    public int[] numValue;
    public UndoType undoType;
    public Document[] documents;
    public DocumentType docType;

    public UserAction(GameObject[] objects, UndoType uType, int[] numVal, Document[] d)
    {
        objectList = objects;
        undoType = uType;
        numValue = numVal;
        documents = d;
        docType = DocumentType.InternalBarcode;
        //for (int i = 0; i < objectList.Length; i++)
        //{
        //    Debug.Log("Created object record of Page inside document: " + objectList[i].GetComponent<Page>().myDoc.DocType + " at position " + objectList[i].GetComponent<Page>().currentOrder);
        //    Debug.Log("Double check object record of Page inside document: " + documents[i].DocType + " at position " + numValue[i]);
        //}
    }

    public UserAction(Document[] d, UndoType uType, DocumentType dType = DocumentType.InternalBarcode)
    {
        undoType = uType;
        numValue = null;
        documents = d;
        docType = dType;
    }

}
