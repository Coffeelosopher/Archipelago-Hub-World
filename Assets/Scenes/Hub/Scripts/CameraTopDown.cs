using System;
using UnityEditor.Searcher;
using UnityEngine;

public class CameraTopDown : MonoBehaviour
{
    [Header("Camera Settings")]
    [Tooltip("The target object to follow")]
    public Transform target;
    
    [Tooltip("The offset on the X axis")]
    public float offsetX = 0f;
    
    [Tooltip("The offset on the Z axis")]
    public float offsetZ = 0f;
    
    [Tooltip("The height above the object to follow")]
    public float height = 8.0f;
    
    [Tooltip("The initial rotation of the camera on the Y axis")]
    public float rotationY = 0.0f;
    
    [Tooltip("The downward angle of the camera")]
    public float cameraAngle = 90.0f;
    
    [Tooltip("The smoothness of the camera movement")]
    public float smoothSpeed = 0.1f;
    
    [Tooltip("The smoothness of the camera when transitioning to a new target")]
    public float transitionSmoothSpeed = 0.1f;
    
    [Tooltip("Field of view of the camera")]
    public float fieldOfView = 70f;

    [Header("Axis Constraints")]
    [Tooltip("Freeze the X axis of the camera")]
    public bool freezeX = false;
    
    [Tooltip("Freeze the Y axis of the camera")]
    public bool freezeY = false;
    
    [Tooltip("Freeze the Z axis of the camera")]
    public bool freezeZ = false;
    
    private Vector3 offset;
    private Vector3 desiredPosition;
    
    void Start()
    {
        if (target == null)
        {
            Debug.LogWarning("No target selected for camera!");
            return;
        }
        
        // Set the field of view of the camera
        Camera.main.fieldOfView = fieldOfView;

        UpdateCameraPosition();
    }

    void Update()
    {
        // Set desired position based on target and offset
        desiredPosition = target.position + offset;
        
        // Freeze the camera position on the specified axis
        if (freezeX) desiredPosition.x = transform.position.x;
        if (freezeY) desiredPosition.y = transform.position.y;
        if (freezeZ) desiredPosition.z = transform.position.z;
    }

    void LateUpdate()
    {
        // Smoothly move the camera to the desired position
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
        transform.position = smoothedPosition;
    }

    // Change the target object to follow
    public void ChangeTarget(Transform newTarget)
    {
        if (newTarget == null)
        {
            Debug.LogWarning("No target selected for camera to lock onto!");
            return;
        }

        target = newTarget;
        
        // Lerps the camera to the new target
        Vector3 desiredPositionNewTarget = target.position + offset;
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPositionNewTarget, transitionSmoothSpeed);
        transform.position = smoothedPosition;
    }
    
    // TODO - Implement onEnable function and ToggleMeshRenderer(true) function add this function to start()
    
    public void OnValidate()
    {
        // Update all inspector values
        offset = new Vector3(offsetX, height, offsetZ);
        Camera.main.fieldOfView = fieldOfView;
    }
    
    private void UpdateCameraPosition()
    {
        // Set the camera offset based on camera angle and the target object
        offset = new Vector3(offsetX, height, offsetZ);
        desiredPosition = target.position + offset;
        transform.position = desiredPosition;
        
        // Set camera rotation
        transform.rotation = Quaternion.Euler(cameraAngle, rotationY, 0.0f);
    }
}