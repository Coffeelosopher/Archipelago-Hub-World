using UnityEngine;

public class FadeScreen : MonoBehaviour
{
    float timer = 5f;
    GameObject fadeScreen;

    void Start()
    {
        fadeScreen = GameObject.Find("FadeScreen");
    }
    
    void Update()
    {
        Material material = fadeScreen.GetComponent<CanvasRenderer>().GetMaterial();
        if (material != null)
        {
            timer -= Time.deltaTime;
        
            if (timer >= 0)
            {
                material.color = new Color(0, 0, 0, timer);
            }
            else
            {
                Destroy(fadeScreen);
            }
        }
    }
}