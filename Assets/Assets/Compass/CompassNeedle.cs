using TMPro;
using UnityEngine;

public class CompassNeedle : MonoBehaviour
{
	public GameObject targetObject;
    public TextMeshProUGUI output;
    private GameObject up_arrow;
    private GameObject down_arrow;

    void Start()
    {
        up_arrow = GameObject.Find("compass_up_arrow");
        down_arrow = GameObject.Find("compass_down_arrow");
    }
    
    void Update()
    {
        /*Vector3 target;
        if (targetObject != null)
        {
            target = targetObject.transform.position; //point to target object
        }
        else
        {
            target = transform.position + Vector3.forward; //point north by default
        }*/
        //output.text = "Target: " + targetObject.name;
        
        Vector3 target = targetObject.transform.position;
        
        Vector3 relativeTarget = transform.parent.InverseTransformPoint(target);
        
        float needleRotation = Mathf.Atan2(relativeTarget.x, relativeTarget.z) * Mathf.Rad2Deg;
        
        transform.localRotation = Quaternion.Euler(0, 0, needleRotation);

        float playerPosY = GameObject.FindGameObjectWithTag("Player").transform.position.y;
        
        if (target.y > playerPosY + 10)
        {
            up_arrow.SetActive(true);
            down_arrow.SetActive(false);
        }
        else if (target.y < playerPosY - 10)
        {
            up_arrow.SetActive(false);
            down_arrow.SetActive(true);
        }
        else
        {
            up_arrow.SetActive(false);
            down_arrow.SetActive(false);
        }
    }
}
