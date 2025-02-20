using UnityEngine;

public class PlaneFollowCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 10f;
    public float height = 2f;
    public float smoothSpeed = 0.125f;

    private Vector3 offset;

    void Start()
    {
    }

    void LateUpdate()
    {
        offset = new Vector3(0, height, -distance);
        Vector3 desiredPosition = target.position + target.TransformDirection(offset);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
        transform.LookAt(target);
    }
}