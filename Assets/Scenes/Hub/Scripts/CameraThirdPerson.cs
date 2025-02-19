using UnityEngine;

public class CameraThirdPerson : MonoBehaviour
{
    public Transform target;
    
    [Tooltip("The distance from the target")]
    public float distance = 6f;
    
    [Tooltip("Field of view of the camera")]
    public float fieldOfView = 70f;
    
    [Tooltip("Smoothness of the camera movement following the target")]
    public float smoothSpeed = 0.9f;
    
    [Tooltip("Speed of the camera rotation")]
    public float rotationSpeed = 5f;
    
    [Header("Camera Constraints")]
    [Tooltip("Minimum vertical angle the camera can look")]
    public float minVerticalAngle = -70f;
    
    [Tooltip("Maximum vertical angle the camera can look")]
    public float maxVerticalAngle = 70f;

    private Vector3 offset;
    private float currentAngleX = 0f;
    private float currentAngleY = 10f;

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

        // Set the field of view of the camera
        Camera.main.fieldOfView = fieldOfView;
        
        offset = new Vector3(0, 0, -distance);
        UpdateCameraPosition();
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

    void LateUpdate()
    {
        // Apply vertical and horizontal rotation to the camera
        Quaternion rotation = Quaternion.Euler(currentAngleY, currentAngleX, 0);
        // Calculate the desired position of the camera
        Vector3 desiredPosition = target.position + rotation * offset;

        // Smoothly move the camera to the desired position
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
        transform.LookAt(target);
    }
    
    public void OnValidate()
    {
        // Update all inspector values
        offset = new Vector3(0, 0, -distance);
        Camera.main.fieldOfView = fieldOfView;
    }
    
    private void UpdateCameraPosition()
    {
        // Set rotation and position of the camera
        Quaternion rotation = Quaternion.Euler(currentAngleY, currentAngleX, 0);
        Vector3 desiredPosition = target.position + rotation * offset;

        // Apply the desired position and rotation to the camera
        transform.position = desiredPosition;
        transform.LookAt(target);
    }
}