using UnityEngine;
using UnityEngine.UI;

public class FolderSave : MonoBehaviour
{
    Text myText;
    string myName;

    void Start()
    {
        myText = GetComponentInChildren<Text>();
        myName = myText.text + ".xml";
    }

    public void SetSelectedFile()
    {   // Not currently used
        UIMain.instance.SetSelectedFileName(myName);
    }
}
