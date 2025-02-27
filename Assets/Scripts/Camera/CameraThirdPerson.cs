using UnityEngine;

/// <summary>
/// Controls the third-person camera behavior in the game.
/// </summary>
public class CameraThirdPerson : MonoBehaviour
{
    [Header("Camera Settings")]
    public Transform target;
    
    [Tooltip("The player's body game object (for hiding the mesh)")]
    public GameObject playerMesh;
    
    [Tooltip("The distance from the target")]
    public float distance = 6f;
    public float height = 2f;
    
    [Tooltip("Field of view of the camera")]
    public float fieldOfView = 70f;
    
    [Tooltip("Speed of the camera rotation")]
    public float rotationSpeed = 5f;
    
    [Header("Camera Constraints")]
    [Tooltip("Minimum vertical angle the camera can look")]
    public float minVerticalAngle = -70f;
    
    [Tooltip("Maximum vertical angle the camera can look")]
    public float maxVerticalAngle = 50f;

    private Vector3 offset;
    private float currentAngleX = 0f;
    private float currentAngleY = 10f;
    private float cameraPitch = 0f;

    void Start()
    {
        if (target == null)
        {
            Debug.LogWarning("No target selected for camera!");
            return;
        }
        
        // Hide the cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        // Show the player's body mesh
        ToggleMeshRenderer(true);

        // Set the field of view of the camera
        Camera.main.fieldOfView = fieldOfView;
        
        offset = new Vector3(0, height, -distance);
        UpdateCameraPosition();
    }

    void Update()
    {
        // Get mouse input
        float mouseX = Input.GetAxis("Mouse X") * rotationSpeed;
        float mouseY = -Input.GetAxis("Mouse Y") * rotationSpeed;
        
        currentAngleX += mouseX;
        currentAngleY += mouseY;
        
        // Clamp the vertical angle
        currentAngleY = Mathf.Clamp(currentAngleY, minVerticalAngle, maxVerticalAngle);
    }

    void LateUpdate()
    {
        // Apply vertical and horizontal rotation to the camera
        Quaternion rotation = Quaternion.Euler(currentAngleY, currentAngleX, 0);
        // Calculate the desired position of the camera
        Vector3 desiredPosition = target.position + rotation * offset;

        // Smoothly move the camera to the desired position
        transform.position = Vector3.Lerp(transform.position, desiredPosition, 1.0f);
        transform.LookAt(target);

        // Rotate the player to match the camera's horizontal rotation
        target.rotation = Quaternion.Euler(0, currentAngleX, 0);
    }
    
    public void OnValidate()
    {
        // Update all inspector values
        offset = new Vector3(0, 0, -distance);
        Camera.main.fieldOfView = fieldOfView;
    }

    public void OnEnable()
    {
        // Reset the camera's horizontal angle to match the player's current rotation.
        if (target != null)
        {
            currentAngleX = target.eulerAngles.y;
            target.rotation = Quaternion.Euler(0, currentAngleX, 0);
        }
        ToggleMeshRenderer(true);
    }

    /// <summary>
    /// Updates the camera's position and rotation based on the current angles and offset.
    /// </summary>
    private void UpdateCameraPosition()
    {
        // Set rotation and position of the camera
        Quaternion rotation = Quaternion.Euler(currentAngleY, currentAngleX, 0);
        Vector3 desiredPosition = target.position + rotation * offset;

        // Apply the desired position and rotation to the camera
        transform.position = desiredPosition;
        transform.LookAt(target);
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