using UnityEngine;

/// <summary>
/// Controls the first-person camera behavior, including rotation and position.
/// </summary>
public class CameraFirstPerson : MonoBehaviour
{
    [Header("Camera Settings")]
    [Tooltip("The player's body transform (for rotating left/right)")]
    public Transform player;

    [Tooltip("The player's body game object (for hiding the mesh)")]
    public GameObject playerMesh;

    [Tooltip("Mouse sensitivity for looking around")]
    public float mouseSensitivity = 300f;

    [Tooltip("Field of view of the camera")]
    public float fieldOfView = 70f;

    [Tooltip("Height of the camera from the players center")]
    public float cameraHeight = 1.0f;

    [Header("Camera Constraints")]
    [Tooltip("Minimum vertical angle the camera can look")]
    public float minVerticalAngle = -90f;

    [Tooltip("Maximum vertical angle the camera can look")]
    public float maxVerticalAngle = 90f;

    private float rotationX = 0f; // Tracks vertical rotation
    private float rotationY = 0f; // Tracks horizontal rotation
    private float currentMouseX; // Tracks current mouse movement on X axis
    private float currentMouseY; // Tracks current mouse movement on Y axis

    private void Start()
    {
        // Lock and hide the cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Set the field of view of the camera
        Camera.main.fieldOfView = fieldOfView;
        
        // Hide the player's body mesh
        ToggleMeshRenderer(false);
    }

    private void Update()
    {
        // Get mouse input
        currentMouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        currentMouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        // Rotate the camera vertically (up and down)
        rotationX -= currentMouseY; // Subtract to invert vertical movement
        rotationX = Mathf.Clamp(rotationX, minVerticalAngle, maxVerticalAngle); // Clamp vertical rotation
        
        // Rotate the camera horizontally (left and right)
        rotationY += currentMouseX;
    }

    private void LateUpdate()
    {
        // Apply vertical and horizontal rotation to the camera
        transform.rotation = Quaternion.Euler(rotationX, rotationY, 0f);

        transform.position = player.position;
        // Moves camera up to head level
        transform.position += Vector3.up * cameraHeight;

        // Rotate the player body horizontally (left and right)
        player.Rotate(Vector3.up * currentMouseX);
    }

    private void OnValidate()
    {
        // Update all inspector values
        Camera.main.fieldOfView = fieldOfView;
    }

    private void OnEnable()
    {
        // Lock and hide the cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        // Hide the player's body mesh
        ToggleMeshRenderer(false);
    }

    /// <summary>
    /// Toggles the visibility of the player's body mesh.
    /// </summary>
    /// <param name="show">If true, the mesh will be shown; otherwise, it will be hidden.</param>
    private void ToggleMeshRenderer(bool show = false)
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
