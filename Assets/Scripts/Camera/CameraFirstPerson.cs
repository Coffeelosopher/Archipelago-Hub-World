using System;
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
    public float mouseSensitivity = 250f;

    [Tooltip("Field of view of the camera")]
    public float fieldOfView = 70f;

    [Tooltip("Height of the camera from the player's center")]
    public float cameraHeight = 1.0f;

    [Header("Camera Constraints")]
    [Tooltip("Minimum vertical angle the camera can look")]
    public float minVerticalAngle = -90f;

    [Tooltip("Maximum vertical angle the camera can look")]
    public float maxVerticalAngle = 90f;

    [Header("View Bobbing Settings")]
    [Tooltip("Amount of bobbing")]
    public float bobbingAmount = 0.05f;

    [Tooltip("Speed of bobbing")]
    public float baseBobbingSpeed = 14f;
    
    [Tooltip("How quickly the player’s rotation resets when not boosting.")]
    public float rotationResetSpeed = 5f;
    
    private float rotationX = 0f; // Vertical rotation
    private float rotationY = 0f; // Horizontal rotation
    private float currentMouseX;  // Mouse input X
    private float currentMouseY;  // Mouse input Y
    private float bobbingTimer = 0f; // Timer for bobbing effect
    private PlayerController playerController; // Reference to the player controller
    public bool lockCamera = false; // Lock the camera movement

    
    private void Start()
    {
        // Lock and hide the cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Set the camera's field of view
        Camera.main.fieldOfView = fieldOfView;
        
        // Hide the player's body mesh if not needed in first-person view
        // ToggleMeshRenderer(false);
        
        // Get the player controller component
        playerController = player.GetComponent<PlayerController>();
    }
    
    private void Update()
    {
        if (!lockCamera)
        {
            // Get mouse input
            currentMouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
            currentMouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

            // Adjust vertical rotation (inverting Y input)
            rotationX -= currentMouseY;
            rotationX = Mathf.Clamp(rotationX, minVerticalAngle, maxVerticalAngle);

            // Adjust horizontal rotation
            //rotationY += currentMouseX;
        }
        else
        {
            //lock the camera
            currentMouseX = 0;
            currentMouseY = 0;
            
            rotationX += currentMouseX;
            rotationX = Mathf.Clamp(rotationX, minVerticalAngle, maxVerticalAngle);
        }
    }
    
    private void LateUpdate()
    {
        
        
        // Calculate bobbing offset
        Vector3 bobbingOffset = Vector3.zero;
        if (playerController.isGrounded)
        {
            float waveslice = 0.0f;
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");

            if (Mathf.Approximately(horizontal, 0f) && Mathf.Approximately(vertical, 0f))
            {
                bobbingTimer = 0f;
            }
            else
            {
                waveslice = Mathf.Sin(bobbingTimer);
                float currentSpeed = playerController.speed;
                if (Input.GetKey(KeyCode.LeftShift))
                    currentSpeed = playerController.sprintSpeed * 0.5f;

                bobbingTimer += baseBobbingSpeed * (currentSpeed / playerController.speed) * Time.deltaTime;
                if (bobbingTimer > Mathf.PI * 2)
                    bobbingTimer -= Mathf.PI * 2;
            }

            if (waveslice != 0)
            {
                float translateChange = waveslice * bobbingAmount;
                float totalAxes = Mathf.Abs(horizontal) + Mathf.Abs(vertical);
                totalAxes = Mathf.Clamp(totalAxes, 0f, 1f);
                translateChange *= totalAxes;
                bobbingOffset = Vector3.up * translateChange;
            }
            transform.position = player.position + (Vector3.up * cameraHeight) + bobbingOffset;
            // Set camera rotation
        }
        else
        {
            // If the player is not grounded, set the camera's position to the player's position and the bobbing offset
            // is not applied
            Vector3 firstPersonOffset = new Vector3(0, cameraHeight, 0);
            transform.position = player.position + player.TransformVector(firstPersonOffset);
        }
        // Set the camera's world position based on the player's position,
        // adding a fixed height and the bobbing offset.
        Quaternion targetRotation = Quaternion.Euler(0, player.eulerAngles.y, 0);
        player.rotation = Quaternion.Slerp(player.rotation, targetRotation, Time.deltaTime * rotationResetSpeed);

        // Rotate the player's body horizontally (so that mouse movement rotates the player)
        player.Rotate(Vector3.up * currentMouseX);
        transform.rotation = Quaternion.Euler(rotationX, player.rotation.eulerAngles.y, 0f);
    }

    private void OnValidate()
    {
        if (Camera.main != null)
        {
            Camera.main.fieldOfView = fieldOfView;
        }
    }

    public void initializeRotation()
    {
        // Initialize camera rotation to match the player's
        rotationX = player.eulerAngles.x;
        if (rotationX > 180)
            rotationX -= 360;
        rotationY = player.eulerAngles.y;
        transform.rotation = Quaternion.Euler(rotationX, rotationY, 0f);
    }

    private void OnEnable()
    {
        initializeRotation();

        // Hide the player's mesh if needed
        // ToggleMeshRenderer(false);
    }

    /// <summary>
    /// Toggles the visibility of the player's body mesh.
    /// </summary>
    /// <param name="show">If true, the mesh will be shown; otherwise, it will be hidden.</param>
    private void ToggleMeshRenderer(bool show = false)
    {
        MeshRenderer mr = playerMesh.GetComponent<MeshRenderer>();
        if (!mr)
        {
            Debug.LogWarning("No mesh renderer found on player body!");
            return;
        }
        mr.enabled = show;
    }
}
