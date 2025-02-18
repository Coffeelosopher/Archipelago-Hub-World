using UnityEngine;

public class CameraFirstPerson : MonoBehaviour
{
    [Header("Camera Settings")]
    [Tooltip("The player's body transform (for rotating left/right)")]
    public Transform player;

    [Tooltip("The player's body game object (for hiding the mesh)")]
    public GameObject playerMesh;

    [Tooltip("Mouse sensitivity for looking around")]
    public float mouseSensitivity = 100f;

    [Tooltip("Field of view of the camera")]
    public float fieldOfView = 70f;

    [Tooltip("Height of the camera from the players center")]
    public float cameraHeight = 1.0f;

    [Header("Camera Constraints")]
    [Tooltip("Minimum vertical angle the camera can look")]
    public float minVerticalAngle = -90f;

    [Tooltip("Maximum vertical angle the camera can look")]
    public float maxVerticalAngle = 90f;

    private float xRotation = 0f; // Tracks vertical rotation
    private float yRotation = 0f; // Tracks horizontal rotation

    void Start()
    {
        // Lock and hide the cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Set the field of view of the camera
        Camera.main.fieldOfView = fieldOfView;
        
        // Hide the player's body mesh
        ToggleMeshRenderer(false);
    }

    void Update()
    {
        // Get mouse input
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        // Rotate the camera vertically (up and down)
        xRotation -= mouseY; // Subtract to invert vertical movement
        xRotation = Mathf.Clamp(xRotation, minVerticalAngle, maxVerticalAngle); // Clamp vertical rotation
        
        // Rotate the camera horizontally (left and right)
        yRotation += mouseX;

        // Apply vertical and horizontal rotation to the camera
        transform.rotation = Quaternion.Euler(xRotation, yRotation, 0f);

        transform.position = player.position;
        // Moves camera up to head level
        transform.position += Vector3.up * cameraHeight;

        // Rotate the player body horizontally (left and right)
        player.Rotate(Vector3.up * mouseX);
    }

    public void ToggleMeshRenderer(bool show)
    {
        // Check if the player body has a mesh renderer
        if (!playerMesh.GetComponent<MeshRenderer>())
        {
            Debug.LogWarning("No mesh renderer found on player body!");
            return;
        }
        // Toggle the player's body mesh
        playerMesh.GetComponent<MeshRenderer>().enabled = show;
    }
}
