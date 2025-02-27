using System;
using UnityEngine;

/// <summary>
/// Controls the camera to follow the player in both first-person and third-person modes.
/// </summary>
public class RocketCamera : MonoBehaviour
{
    [Header("Target Settings")]
    [Tooltip("The player transform to follow.")]
    public Transform target;
    
    [Header("Third-Person Settings")]
    [Tooltip("Offset from the target in third-person mode.")]
    public Vector3 thirdPersonOffset = new Vector3(0, 2, -6);
    
    [Header("First-Person Settings")]
    [Tooltip("Offset from the target’s position for first-person view (e.g. head height).")]
    public Vector3 firstPersonOffset = new Vector3(0, 1.5f, 0);
    
    [Header("Camera Constraints")]
    [Tooltip("Minimum vertical angle the camera can look")]
    public float minVerticalAngle = -180f;
    
    [Tooltip("Maximum vertical angle the camera can look")]
    public float maxVerticalAngle = 180f;
    
    [Header("Camera Rotation Settings")]
    public float mouseSensitivity = 5f;

    private float cameraYaw = 0f;
    private float cameraPitch = 0f;
    private Camera cam;
    
    /// <summary>
    /// Gets or sets a value indicating whether the camera is in first-person mode.
    /// </summary>
    public bool FirstPerson { get; set; }

    /// <summary>
    /// Initializes the camera component.
    /// </summary>
    // private void Awake()
    // {
    //     cam = GetComponent<Camera>();
    // }

    /// <summary>
    /// Initializes camera rotation to match player's rotation when enabled.
    /// </summary>
    private void OnEnable()
    {
        // Initialize camera rotation to match player's rotation
        cameraYaw = target.eulerAngles.y;
        cameraPitch = target.eulerAngles.x;
        transform.rotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
    }

    /// <summary>
    /// Updates the camera position and rotation based on mouse input and mode.
    /// </summary>
    private void LateUpdate()
    {
        // if (cam.enabled)
        // {
            // Handle mouse input for camera rotation
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            cameraYaw += mouseX;
            cameraPitch -= mouseY;
            cameraPitch = Mathf.Clamp(cameraPitch, minVerticalAngle, maxVerticalAngle);

            transform.rotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
            target.rotation = transform.rotation;

            // Update camera position based on mode
            if (FirstPerson)
            {
                transform.position = target.position + target.TransformVector(firstPersonOffset);
            }
            else
            {
                // Third-person offset relative to camera's rotation
                transform.position = target.position + transform.rotation * thirdPersonOffset;
            }
        // }
    }
}