using System;
using UnityEngine;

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

    [Header("View Bobbing Settings")]
    [Tooltip("Amount of bobbing")]
    public float bobbingAmount = 0.05f;

    [Tooltip("Speed of bobbing")]
    public float baseBobbingSpeed = 14f;
    
    private float rotationX = 0f; // Tracks vertical rotation
    private float rotationY = 0f; // Tracks horizontal rotation
    private float currentMouseX; // Tracks current mouse movement on X axis
    private float currentMouseY; // Tracks current mouse movement on Y axis
    private float bobbingTimer = 0f; // Timer for view bobbing
    private PlayerController playerController; // Reference to the player controller

    private void Start()
    {
        // Lock and hide the cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Set the field of view of the camera
        Camera.main.fieldOfView = fieldOfView;
        
        // Hide the player's body mesh
        ToggleMeshRenderer(false);
        
        // Get the player controller component
        playerController = player.GetComponent<PlayerController>();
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


        if (playerController.isGrounded)
        {

            // Calculate bobbing effect
            float waveslice = 0.0f;
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");

            if (Math.Abs(horizontal) == 0 && Math.Abs(vertical) == 0)
            {
                bobbingTimer = 0.0f;
            }
            else
            {
                waveslice = Mathf.Sin(bobbingTimer);
                float currentSpeed = playerController.speed;
                if (Input.GetKey(KeyCode.LeftShift))
                {
                    currentSpeed = playerController.sprintSpeed;
                }
                bobbingTimer += baseBobbingSpeed * (currentSpeed / playerController.speed) * Time.deltaTime;
                if (bobbingTimer > Mathf.PI * 2)
                {
                    bobbingTimer -= Mathf.PI * 2;
                }
            }

            if (waveslice != 0)
            {
                float translateChange = waveslice * bobbingAmount;
                float totalAxes = Mathf.Abs(horizontal) + Mathf.Abs(vertical);
                totalAxes = Mathf.Clamp(totalAxes, 0.0f, 1.0f);
                translateChange *= totalAxes;
                transform.position += Vector3.up * translateChange;
            }
        }

        /*
        transform.position = player.position;
        // Moves camera up to head level
        transform.position += Vector3.up * cameraHeight;
        */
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
        
        // Set the camera's rotation to match the player's rotation
        rotationX = player.eulerAngles.x;
        rotationY = player.eulerAngles.y;
        transform.rotation = Quaternion.Euler(rotationX, rotationY, 0f);

        // Hide the player's body mesh
        ToggleMeshRenderer(false);
    }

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