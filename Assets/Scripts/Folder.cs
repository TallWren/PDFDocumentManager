using System.Collections.Generic;
using System;


// Folder is the overarching object that contains all documents and pages. It does not exist on any gameObject. 
// Possible future uses for this class include sending and recieving information from the server.
public class Folder
{
    public Dictionary<string, Document> documentMap;
    Document activeDoc;
    public static Folder activeFolder;
    public string path;
    string currentUser;  // Will use when login system is implemented
    public string ID;
    public string name;
    public event Action removalEvent;

    public Folder (Dictionary<string,Document> docMap, string filePath, string user, string id)
    {
        if(activeFolder != null)
        {
            activeFolder.ClearFolder();
        }
        activeFolder = this;
        documentMap = docMap;
        path = filePath;
        currentUser = user;
        ID = id;
        name = filePath.Substring(filePath.LastIndexOf(@"/") + 1);
        RegisterEvent();
        UIMain.instance.UpdateFolderDisplayName();
    }

    void RegisterEvent()
    {
        foreach (Document doc in documentMap.Values)
        {
            doc.myFolder = this;
            doc.RegisterWithFolder();
            foreach (Page pg in doc.pageMap.Values)
            {
                pg.RegisterWithFolder();
            }
        }
        UIMain.instance.RegisterWithFolder();
    }

    public void ClearFolder()
    {
        if(removalEvent != null)
        {
            removalEvent();
        }

        foreach (Document doc in documentMap.Values)
        {
            doc.pageMap.Clear();
        }
        documentMap.Clear();
    }



}
