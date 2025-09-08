using UnityEngine;
using System.Net;
using System.IO;

public class Network : MonoBehaviour
{
    string rootPDFDir;
    public static Network instance;
    public static string username;

    void Awake()
    {
        username = "Bob";
        rootPDFDir = Application.streamingAssetsPath;
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            instance = this;
        }
    }

    public string FetchXML()
    {   // Fetches the XML with information about the pdf, or the XML that contains everything, depending on what we go with.
        string xml = null;
        // Uncomment once actually attempting to connect to the server.

        string URI = "http://10.0.0.8/cgi-bin/test.cgi?user=Kenneth&password=Password&action=new";
        //string myParameters = "";
        using (WebClient client = new WebClient())
        {
            //client.Headers.Add("KEY", username); // Unsure if we are using headers so commented out for the moment.
            try
            {
                xml = client.DownloadString(URI);
            }
            catch (WebException e)
            {
                Debug.LogError("Error returned: " + e );
                Debug.LogError("Connection Failed: Defaulting to test pdf");
                string temppath = Application.streamingAssetsPath;
                temppath = Path.Combine(temppath, "testpdfXML.xml");
                xml = File.ReadAllText(temppath);
                //throw e;
            }
        }
        if (xml == null)
        {
            Debug.LogError("OH NOOOOOOOO! XML is null.");
        }
        // Temporary code to load an XML from disk.
        /* string temppath = Application.streamingAssetsPath;
         temppath = Path.Combine(temppath, "testpdfXML.xml");
         string xml = File.ReadAllText(temppath);*/

        return xml;
    }

    public string FetchPDF(string filepath)
    { // Fetches the pdf itself, assuming we go that route.
        string fileName = filepath.Substring(filepath.LastIndexOf(@"/") + 1);
        string downloadPath = Path.Combine(rootPDFDir, fileName);

        using (WebClient client = new WebClient())
        {
            client.DownloadFile(filepath, downloadPath);
        }
        return downloadPath;
    }

    public bool SendFile(string xmlDoc, string ID, string filePath)
    {

        // filePath is the file path of the pdf on the server.
        using (WebClient client = new WebClient())
        {
            string URI = "http://10.0.0.8/cgi-bin/test.cgi"; //file=" + ID ; // Address to go in here.
            //string URI = "http://10.0.0.8/cgi-bin/test.cgi"; //file=" + ID ; // Address to go in here.
            //client.Headers.Add("KEY", username); // Unsure if we are using headers so commented out for the moment.
            try
            {
                string uriID = System.Uri.EscapeDataString(ID);
                string uriXML = System.Uri.EscapeDataString(xmlDoc);

                client.UploadString(URI, "POST", @"user=Kenneth&password=Password&action=done&file=" + uriID + "&xml=" + uriXML);
                //client.UploadFile(URI, filePath);
                return true;
            }
            catch (WebException e)
            {
                Debug.Log("Error returned: " + e);
                return false;
            }
        }
    }
}
