using UnityEngine;
using UnityEngine.UI;

public class collapsibleMechanic : MonoBehaviour
{
    //this script runs on a button, when the button is clicked, it will hide all children of the parent object
    //except itself and its childrend
    
    public Button thisbutton;
    public Image arrowImage;
    public GameObject parentObject;
    private GameObject[] children;
    
    void Start()
    {
        thisbutton.onClick.AddListener(TaskOnClick);
        children = new GameObject[parentObject.transform.childCount];
        for (int i = 0; i < parentObject.transform.childCount; i++)
        {
            children[i] = parentObject.transform.GetChild(i).gameObject;
        }
    }

    void UpdateChildren()
    {
        children = new GameObject[parentObject.transform.childCount];
        for (int i = 0; i < parentObject.transform.childCount; i++)
        {
            children[i] = parentObject.transform.GetChild(i).gameObject;
        }
    }
    
    void TaskOnClick()
    {
        UpdateChildren();
        if (arrowImage != null)
        {
            arrowImage.transform.Rotate(0, 0, 180);
        }
        foreach (GameObject child in children)
        {
            Debug.Log("Test" + child.name);
            if (child != thisbutton.gameObject)
            {
                child.SetActive(!child.activeSelf);
            }
        }
    }
    
    
}
