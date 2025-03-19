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
    public float mouseSensitivity = 25f;
    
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
    
    public float rotationSmoothTime = 0.1f;

    private float currentMouseX;
    private float currentMouseY;
    private Vector3 currentVelocity;
    private float rotationX = 0f; // Vertical rotation
    private float rotationY = 0f; // Horizontal rotation
    private Vector2 rotationInput;
    private Vector2 rotationVelocity;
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
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // Apply smoothing using SmoothDamp
        rotationInput.x = Mathf.SmoothDamp(
            rotationInput.x, 
            mouseX, 
            ref rotationVelocity.x, 
            rotationSmoothTime
        );

        rotationInput.y = Mathf.SmoothDamp(
            rotationInput.y, 
            mouseY, 
            ref rotationVelocity.y, 
            rotationSmoothTime
        );

        rotationY += rotationInput.x;
        rotationX -= rotationInput.y;
        rotationX = Mathf.Clamp(rotationX, minVerticalAngle, maxVerticalAngle);
    }
    
    /// <summary>
    /// Updates the camera position and rotation every frame.
    /// </summary>
    void LateUpdate()
    {
        if (player == null) return;

        try
        {

            // Calculate camera rotation and position
            Quaternion verticalRotation = Quaternion.Euler(rotationX, 0, 0);
            Quaternion finalRotation = Quaternion.Euler(rotationX, rotationY, 0); // Use stored rotations

            // Calculate desired position relative to the player
            Vector3 desiredPosition = player.position + finalRotation * offset;

            // Handle collision checks and adjust camera position
            Vector3 sphereCastOrigin = player.position + Vector3.up * height;
            Vector3 direction = (desiredPosition - sphereCastOrigin).normalized;
            float distance = Vector3.Distance(desiredPosition, sphereCastOrigin);
            float adjustedDistance = maxDistance;

            if (Physics.SphereCast(sphereCastOrigin, 0.5f, direction, out RaycastHit hit, distance, collisionLayers))
            {
                adjustedDistance = Mathf.Clamp(hit.distance - collisionOffset, minDistance, maxDistance);
            }

            // Apply final camera position and rotation
            Vector3 collisionOffsetPosition = new Vector3(0, height, -adjustedDistance);
            desiredPosition = player.position + finalRotation * collisionOffsetPosition;
            desiredPosition.y = Mathf.Max(desiredPosition.y, player.position.y + height * 0.1f);

            //transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, 0.1f);
            try
            {

                transform.position = desiredPosition;
                transform.LookAt(player.position + Vector3.up * height);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Error in LateUpdate: " + e.Message);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error in LateUpdate: " + e.Message);
        }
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