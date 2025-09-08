using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class ProgressBar : MonoBehaviour
{
    public Image progressBar;
    public Text progressText;
    float updateTicks, currentTick;
    public static ProgressBar instance;

    void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
        else if (instance != this)
        {
            Destroy(this.gameObject);
        }
        gameObject.SetActive(false);
    }

    public void InitializeProgress(string message, int count)
    {
        updateTicks = count;
        currentTick = 1;
        progressText.text = message + " " + currentTick.ToString() + "/" + updateTicks.ToString();
        progressBar.transform.localScale = new Vector3(currentTick / updateTicks, 1);
        gameObject.SetActive(true);
    }

    public void UpdateProgress(string message, int delta)
    {
        currentTick += delta;
        progressText.text = message + " " + currentTick.ToString() + "/" + updateTicks.ToString();
        float progress = currentTick / updateTicks;
        progressBar.transform.localScale = new Vector3(progress, 1);
    }

    public void ResetProgress()
    {
        gameObject.SetActive(false);
    }
}
