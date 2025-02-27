using UnityEngine;

/// <summary>
/// CameraTwoAndAHalfD class controls the camera behavior in a 2.5D game environment.
/// </summary>
public class CameraTwoAndAHalfD : MonoBehaviour
{
    [Header("Camera Settings")]
    [Tooltip("The target object to follow")]
    public Transform target;
    
    [Tooltip("The player's body game object (for hiding the mesh)")]
    public GameObject playerMesh;
    
    [Tooltip("The offset on the X axis")]
    public float offsetX = 0f;
    
    [Tooltip("The offset on the Z axis")]
    public float offsetZ = -8.0f;
    
    [Tooltip("The height above the object to follow")]
    public float height = 0.0f;
    
    [Tooltip("The initial rotation of the camera on the Y axis")]
    public float rotationY = 0.0f;
    
    [Tooltip("The downward angle of the camera")]
    public float cameraAngle = 0.0f;
    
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
    public bool freezeZ = true;
    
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
        
        ToggleMeshRenderer(true);
        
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
    
    /// <summary>
    /// Changes the target object that the camera follows. Use this method of desired.
    /// </summary>
    /// <param name="newTarget">The new target Transform to follow.</param>
    public void ChangeTarget(Transform newTarget)
    {
        // Check if a new target has been selected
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
    
    public void OnValidate()
    {
        // Update all inspector values
        offset = new Vector3(offsetX, height, offsetZ);
        Camera.main.fieldOfView = fieldOfView;
    }
    
    public void OnEnable()
    {
        ToggleMeshRenderer(true);
    }
    
    /// <summary>
    /// Updates the camera position based on the target and offset values.
    /// </summary>
    private void UpdateCameraPosition()
    {
        // Set the camera offset based on camera angle and the target object
        offset = new Vector3(offsetX, height, offsetZ);
        desiredPosition = target.position + offset;
        transform.position = desiredPosition;
        
        // Set camera rotation
        transform.rotation = Quaternion.Euler(cameraAngle, rotationY, 0.0f);
    }
    
    /// <summary>
    /// Toggles the visibility of the player's body mesh.
    /// </summary>
    /// <param name="show">If true, the mesh is shown; otherwise, it is hidden.</param>
    private void ToggleMeshRenderer(bool show = true)
    {
        // Check if the player body has a mesh renderer
        MeshRenderer mr = playerMesh.GetComponent<MeshRenderer>();
        if (!mr)
        {
            Debug.LogWarning("No mesh renderer found on player body!");
            return;
        }
        // Toggle the player's body mesh
        mr.enabled = show;
    }
}