using TMPro;
using UnityEngine;

public class CompassNeedle : MonoBehaviour
{
	public Vector3 targetPos;
    public string targetName;
    public TextMeshProUGUI targetDistance;
    private GameObject up_arrow;
    private GameObject down_arrow;

    void Start()
    {
        up_arrow = GameObject.Find("compass_up_arrow");
        down_arrow = GameObject.Find("compass_down_arrow");
        targetPos = IslandSelector.getCompassTarget();
    }
    
    void Update()
    {
        targetPos = IslandSelector.getCompassTarget();
        
        Vector3 relativeTarget = transform.parent.InverseTransformPoint(targetPos);
        
        float needleRotation = Mathf.Atan2(relativeTarget.x, relativeTarget.z) * Mathf.Rad2Deg;
        
        transform.localRotation = Quaternion.Euler(0, 0, needleRotation);

        Vector3 playerPos = GameObject.FindGameObjectWithTag("Player").transform.position;
        
        if (targetPos.y > playerPos.y + 10)
        {
            up_arrow.SetActive(true);
            down_arrow.SetActive(false);
        }
        else if (targetPos.y < playerPos.y - 10)
        {
            up_arrow.SetActive(false);
            down_arrow.SetActive(true);
        }
        else
        {
            up_arrow.SetActive(false);
            down_arrow.SetActive(false);
        }
        
        targetDistance.text = "Distance: " + (int) Vector3.Distance(playerPos, targetPos) + "m";
    }
}
