using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Controls the third-person camera behavior in the game.
/// </summary>
public class CameraThirdPerson : MonoBehaviour
{
    [FormerlySerializedAs("target")] [Header("Camera Settings")]
    public Transform player;
    
    [Tooltip("The player's body game object (for hiding the mesh)")]
    public GameObject playerMesh;
    
    [Tooltip("Base distance from the target")]
    public float maxDistance = 6f;
    public float minDistance = 2f;
    public float height = 2f;
    
    [Tooltip("Field of view of the camera")]
    public float fieldOfView = 70f;
    
    [Tooltip("Speed of the camera rotation")]
    public float mouseSensitivity = 250f;
    
    [Header("Camera Constraints")]
    [Tooltip("Minimum vertical angle the camera can look")]
    public float minVerticalAngle = -70f;
    
    [Tooltip("Maximum vertical angle the camera can look")]
    public float maxVerticalAngle = 70f;

    [Header("Collision Settings")]
    [Tooltip("Layers the camera should collide with")]
    public LayerMask collisionLayers;
    [Tooltip("Offset to prevent camera clipping into obstacles")]
    public float collisionOffset = 0.3f;
    
    [Tooltip("How quickly the player’s rotation resets when not boosting.")]
    public float rotationResetSpeed = 5f;

    private float currentMouseX;
    private float currentMouseY;
    private Vector3 currentVelocity;
    private float rotationX = 0f; // Vertical rotation
    private float rotationY = 0f; // Horizontal rotation
    private Vector3 offset;

    void Start()
    {
        if (player == null)
        {
            Debug.LogWarning("No target selected for camera!");
            return;
        }
        
        // Hide the cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        offset = new Vector3(0, height, -maxDistance);
        
        // Show the player's body mesh
        // ToggleMeshRenderer(true);

        // Set the field of view of the camera
        Camera.main.fieldOfView = fieldOfView;
    }
    
    public void initializeRotation()
    {
        // Initialize camera rotation to match the player's
        currentMouseX = player.eulerAngles.x;
        currentMouseY = player.eulerAngles.y;
        
        Quaternion rotation = Quaternion.Euler(currentMouseX, currentMouseY, 0);
    
        // Calculate the correct position based on the player's current rotation
        transform.position = player.position + rotation * offset;
        transform.LookAt(player);
    }

    private void OnEnable()
    {
        initializeRotation();

        // Hide the player's mesh if needed
        // ToggleMeshRenderer(false);
    }

    void Update()
    {
        // Get mouse input
        currentMouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        currentMouseY = -Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;
        
        // Adjust vertical rotation (inverting Y input)
        rotationX += currentMouseY;
        rotationX = Mathf.Clamp(rotationX, minVerticalAngle, maxVerticalAngle);
    }
    
    /// <summary>
    /// Updates the camera position and rotation every frame.
    /// </summary>
    void LateUpdate()
    {
        if (player == null) return;

        // Rotate player horizontally
        Quaternion targetRotation = Quaternion.Euler(0, player.eulerAngles.y, 0);
        player.rotation = Quaternion.Slerp(player.rotation, targetRotation, Time.deltaTime * rotationResetSpeed);
        player.Rotate(Vector3.up * currentMouseX);

        // Calculate camera rotation and position
        Quaternion verticalRotation = Quaternion.Euler(rotationX, 0, 0);
        Quaternion finalRotation = player.rotation * verticalRotation;
        Vector3 desiredPosition = player.position + finalRotation * offset;
        
        // Check for collisions between camera and target
        Vector3 sphereCastOrigin  = player.position + Vector3.up * height;
        Vector3 direction = (desiredPosition - sphereCastOrigin ).normalized;
        float distance = Vector3.Distance(desiredPosition, sphereCastOrigin );
        float adjustedDistance = maxDistance;
        
        // Use Sphere Cast to check for collisions between camera and target
        Debug.DrawRay(sphereCastOrigin , direction * distance, Color.red);
        bool castHit = false;
        if (Physics.SphereCast(
            sphereCastOrigin , 
            0.5f, 
            direction, 
            out RaycastHit hit, 
            distance, 
            collisionLayers
        ))
        {
            adjustedDistance = Mathf.Clamp(hit.distance - collisionOffset, minDistance, maxDistance);
        }
        Vector3 collisionOffsetPosition = new Vector3(0, height, -adjustedDistance);
        
        float minAllowedY = player.position.y + height * 0.1f; // Adjust this factor as needed.
        
        // Apply final position with collision adjustment
        desiredPosition = player.position + finalRotation * collisionOffsetPosition;
        desiredPosition.y = Mathf.Max(desiredPosition.y, minAllowedY);
        
        transform.position = Vector3.Lerp(transform.position, desiredPosition, 0.8f);
        transform.LookAt(player.position + Vector3.up * height);
    }
    
    public void OnValidate()
    {
        if (Camera.main != null)
        {
            Camera.main.fieldOfView = fieldOfView;
        }
    }

    private void ToggleMeshRenderer(bool show = true)
    {
        MeshRenderer mr = playerMesh.GetComponent<MeshRenderer>();
        if (mr) mr.enabled = show;
        else Debug.LogWarning("No mesh renderer found on player body!");
    }
}