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

    public GameObject cameraManager;
    private CameraManager cameraManagerScript;

    private float rotationX = 0f; // Vertical rotation
    private float rotationY = 0f; // Horizontal rotation
    private Vector2 rotationInput;
    private Vector2 rotationVelocity;
    private Vector3 offset;

    public bool isPaused = false;

    void Start()
    {
        if (player == null)
        {
            Debug.LogWarning("No target selected for camera!");
            return;
        }

        cameraManagerScript = cameraManager.GetComponent<CameraManager>();

        // Hide the cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        offset = new Vector3(0, height, -maxDistance);

        // Set the field of view of the camera
        Camera.main.fieldOfView = fieldOfView;
    }

    public void InitializeRotation()
    {
        // Initialize camera rotation to match the player's
        rotationY = player.eulerAngles.y;
        rotationX = Mathf.Clamp(float.IsNaN(player.eulerAngles.x) ? 0f : player.eulerAngles.x, minVerticalAngle, maxVerticalAngle);
        
        Quaternion rotation = Quaternion.Euler(rotationX, rotationY, 0);

        // Calculate the correct position based on the player's current rotation
        transform.position = player.position + rotation * offset;
        transform.LookAt(player.position + Vector3.up * height);
    }

    private void OnEnable()
    {
        InitializeRotation();
    }
    
    public void switchEnabled()
    {
        isPaused = !isPaused;
    }

    void Update()
    {


        if (isPaused)
        {
            return;
        }


        if (!cameraManagerScript.isThirdPerson)
        {
            transform.position = player.position + new Vector3(0, height, 0.1f); // First-person positioning
            transform.rotation = player.rotation;
            return;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // Apply smoothing using SmoothDamp
        rotationInput.x = Mathf.Clamp(
            Mathf.SmoothDamp(rotationInput.x, mouseX, ref rotationVelocity.x, rotationSmoothTime),
            -360f, 360f
        );

        rotationInput.y = Mathf.Clamp(
            Mathf.SmoothDamp(rotationInput.y, mouseY, ref rotationVelocity.y, rotationSmoothTime),
            minVerticalAngle, maxVerticalAngle
        );

        rotationY = Mathf.Repeat(rotationY + rotationInput.x, 360f);
        rotationX = Mathf.Clamp(rotationX - rotationInput.y, minVerticalAngle, maxVerticalAngle);
    }

    /// <summary>
    /// Updates the camera position and rotation every frame.
    /// </summary>
    void LateUpdate()
    {
        if (player == null || !cameraManagerScript.isThirdPerson) return;

        if (isPaused)
        {
            return;
        }
        
        try
        {
            // Calculate camera rotation and position
            Quaternion finalRotation = Quaternion.Euler(rotationX, rotationY, 0);
            finalRotation = Quaternion.Normalize(finalRotation);
            
            if (float.IsNaN(rotationX) || float.IsNaN(rotationY))
            {
                Debug.LogError($"CameraThirdPerson: Invalid rotation values! rotationX={rotationX}, rotationY={rotationY}");
                rotationX = 0f;
                rotationY = 0f;
            }

            // Calculate desired position relative to the player
            Vector3 desiredPosition = player.position + finalRotation * offset;

            // Handle collision checks and adjust camera position
            Vector3 sphereCastOrigin = player.position + Vector3.up * height;
            Vector3 direction = desiredPosition - sphereCastOrigin;

            if (direction.sqrMagnitude < 0.0001f)
            {
                Debug.LogWarning("CameraThirdPerson: Zero-length direction vector detected.");
                direction = Vector3.forward; // Default direction
            }

            direction.Normalize();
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

            if (!IsValidVector3(desiredPosition))
            {
                Debug.LogError("CameraThirdPerson: Invalid camera position detected! Resetting to player position.");
                transform.position = player.position + Vector3.up * height;
                return;
            }

            transform.position = desiredPosition;
            transform.LookAt(player.position + Vector3.up * height);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error in LateUpdate: " + e.Message);
        }
    }

    private bool IsValidVector3(Vector3 v)
    {
        return !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z));
    }

    public void OnValidate()
    {
        if (Camera.main != null)
        {
            Camera.main.fieldOfView = fieldOfView;
        }
    }
}
