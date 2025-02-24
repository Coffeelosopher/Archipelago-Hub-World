using UnityEngine;

/// <summary>
/// Controls the top-down camera behavior, including following a target, 
/// adjusting position and rotation, and handling various camera settings.
/// </summary>
public class CameraTopDown : MonoBehaviour
{
    [Header("Camera Settings")]
    [Tooltip("The target object to follow")]
    public Transform target;
    
    [Tooltip("The player's body game object (for hiding the mesh)")]
    public GameObject playerMesh;
    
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

        // Hide the player's body mesh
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
    /// Changes the target object for the camera to follow and the player mesh to hide.
    /// </summary>
    /// <param name="newTarget">The new target Transform for the camera to follow.</param>
    /// <param name="newPlayerMesh">The new player GameObject whose mesh will be hidden.</param>
    public void ChangeTarget(Transform newTarget, GameObject newPlayerMesh)
    {
        if (newTarget == null)
        {
            Debug.LogWarning("No target selected for camera to lock onto!");
            return;
        }
        if (newPlayerMesh == null)
        {
            Debug.LogWarning("No player mesh selected for camera to hide!");
            return;
        }

        target = newTarget;
        playerMesh = newPlayerMesh;
        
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