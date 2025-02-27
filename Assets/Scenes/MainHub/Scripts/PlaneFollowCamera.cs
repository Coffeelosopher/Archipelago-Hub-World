using UnityEngine;

/// <summary>
/// A camera that follows a target plane with a specified distance, height, and smooth speed.
/// </summary>
public class PlaneFollowCamera : MonoBehaviour
{
    /// <summary>
    /// The target transform that the camera will follow.
    /// </summary>
    public Transform target;
    
    public float distance = 10f;
    public float height = 2f;
    public float smoothSpeed = 0.125f;

    private Vector3 offset;

    /// <summary>
    /// Updates the camera position and rotation after all Update functions have been called.
    /// </summary>
    void LateUpdate()
    {
        offset = new Vector3(0, height, -distance);
        Vector3 desiredPosition = target.position + target.TransformDirection(offset);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
        transform.LookAt(target);
    }
}