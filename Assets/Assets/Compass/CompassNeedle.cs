using UnityEngine;

public class CompassNeedle : MonoBehaviour
{
	public GameObject targetObject;

    // Update is called once per frame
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
        Vector3 target = targetObject.transform.position;
        
        Vector3 relativeTarget = transform.parent.InverseTransformPoint(target);
        
        float needleRotation = Mathf.Atan2(relativeTarget.x, relativeTarget.z) * Mathf.Rad2Deg;
        
        transform.localRotation = Quaternion.Euler(0, 0, needleRotation);
    }
}
