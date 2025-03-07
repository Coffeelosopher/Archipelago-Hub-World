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
    
    [Tooltip("Base distance from the target")]
    public float maxDistance = 6f;
    public float minDistance = 2f;
    public float height = 2f;
    
    [Tooltip("Field of view of the camera")]
    public float fieldOfView = 70f;
    
    [Tooltip("Speed of the camera rotation")]
    public float rotationSpeed = 5f;
    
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

    private float currentAngleX = 0f;
    private float currentAngleY = 10f;
    private Vector3 currentVelocity;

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
        // ToggleMeshRenderer(true);

        // Set the field of view of the camera
        Camera.main.fieldOfView = fieldOfView;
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
    
    /// <summary>
    /// Updates the camera position and rotation every frame.
    /// </summary>
    void LateUpdate()
    {
        if (target == null) return;

        Quaternion rotation = Quaternion.Euler(currentAngleY, currentAngleX, 0);

        // Calculate initial desired position
        Vector3 dynamicOffset = new Vector3(0, height, -maxDistance);
        Vector3 desiredPosition = target.position + rotation * dynamicOffset;

        // Check for collisions between camera and target
        Vector3 sphereCastOrigin  = target.position + Vector3.up * height;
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
            castHit = true;
            adjustedDistance = Mathf.Clamp(hit.distance - collisionOffset, minDistance, maxDistance);
        }

        // Recalculate position with collision-adjusted distance
        Vector3 collisionOffsetPosition = new Vector3(0, height, -adjustedDistance);
        Vector3 desiredPos = target.position + rotation * collisionOffsetPosition;
        
        float minAllowedY = target.position.y + height * 0.1f; // Adjust this factor as needed.
        desiredPos.y = Mathf.Max(desiredPos.y, minAllowedY);

        if (castHit)
        {
            // Smoothly update camera position
            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref currentVelocity, 0.1f);
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1.0f);
        }

        transform.LookAt(target.position + Vector3.up * height);
        target.rotation = Quaternion.Euler(0, currentAngleX, 0);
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