using System;
using System.Numerics;
using UnityEngine;
using UnityEngine.Serialization;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

/// <summary>
/// Controls the camera to follow the player in both first-person and third-person modes.
/// </summary>
public class RocketCamera : MonoBehaviour
{
    [FormerlySerializedAs("target")]
    [Header("Target Settings")]
    [Tooltip("The player transform to follow.")]
    public Transform player;
    
    [Header("Third-Person Settings")]
    [Tooltip("Offset from the target in third-person mode.")]
    public Vector3 thirdPersonOffset = new Vector3(0, 2, -6);
    
    [Header("First-Person Settings")]
    [Tooltip("Offset from the target’s position for first-person view (e.g. head height).")]
    public Vector3 firstPersonOffset = new Vector3(0, 1.5f, 0);
    
    [Header("Camera Constraints")]
    [Tooltip("Minimum vertical angle the camera can look")]
    public float minVerticalAngle = -90f;
    
    [Tooltip("Maximum vertical angle the camera can look")]
    public float maxVerticalAngle = 90f;
    
    [Header("Camera Rotation Settings")]
    public float mouseSensitivity = 250f;
    
    [Tooltip("How quickly the player’s rotation resets when not boosting.")]
    public float rotationResetSpeed = 5f;

    private float rotationX = 0f;
    private float rotationY = 0f;
    private Camera cam;
    private Vector3 currentVelocity;
    
    /// <summary>
    /// Gets or sets a value indicating whether the camera is in first-person mode.
    /// </summary>
    public bool FirstPerson { get; set; }

    /// <summary>
    /// Initializes camera rotation to match player's rotation when enabled.
    /// </summary>
    private void OnEnable()
    {
        // Initialize camera rotation to match player's rotation
        rotationX = player.eulerAngles.x;
        if (rotationX > 180)
            rotationX -= 360;
        rotationY = player.eulerAngles.y;
        transform.rotation = Quaternion.Euler(rotationX, rotationY, 0f);
    }

    /// <summary>
    /// Updates the camera position and rotation based on mouse input and mode.
    /// </summary>
    private void LateUpdate()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;;
        float mouseY = -Input.GetAxis("Mouse Y") * mouseSensitivity  * Time.deltaTime;;

        rotationY = mouseX;
        rotationX = mouseY;
        rotationX = Mathf.Clamp(rotationX, minVerticalAngle, maxVerticalAngle);
        
        player.Rotate(Vector3.up * rotationY + Vector3.right * rotationX);
        
        // Update camera position based on mode
        if (FirstPerson)
        {
            transform.position = player.position + player.TransformVector(firstPersonOffset);
        }
        else
        {
            // Third-person offset relative to camera's rotation
            // desiredPosition = player.position + transform.rotation * thirdPersonOffset
            Vector3 desiredPosition = player.position + transform.rotation * thirdPersonOffset;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, 0.9f);
        }
    }
}