using UnityEngine;

public class SmoothCameraFollower : MonoBehaviour
{
    public Transform target; 
    public float distance = 10f; 
    public float height = 0.2f;  
    public float smoothSpeed = 0.125f; 

    private Vector3 offset;

    void Start()
    {
        offset = new Vector3(0, height, -distance);
    }

    void FixedUpdate()
    {
       
        Vector3 desiredPosition = target.position + offset;

        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
        
        transform.position = smoothedPosition;

        Quaternion desiredRotation = Quaternion.LookRotation(target.position - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, smoothSpeed);
    }
}