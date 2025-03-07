using UnityEngine;
using UnityEngine.UI;

public class FadeScreen : MonoBehaviour
{
    float timer = 5f;
    
    // Update is called once per frame
    void Update()
    {
        GameObject fadeScreen = GameObject.Find("FadeScreen");
        timer -= Time.deltaTime;
        
        if (timer >= 0)
        {
            fadeScreen.GetComponent<CanvasRenderer>().GetMaterial().color = new Color(0, 0, 0, timer);
        }
        else
        {
            Destroy(fadeScreen);
        }
    }
}