using UnityEngine;

public class CameraFollower : MonoBehaviour
{
    public Transform target;
    
    [Tooltip("The distance from the target")]
    public float distance = 6f;
    
    [Tooltip("The height above the target")]
    public float height = 0.2f;
    
    [Tooltip("Field of view of the camera")]
    public float fieldOfView = 70f;
    
    public float smoothSpeed = 0.125f;
    public float rotationSpeed = 5f;

    private Vector3 offset;
    private float currentAngleX = 0f;
    private float currentAngleY = 30f;
    private bool isRotating = false;

    void Start()
    {
        // Lock and hide the cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Set the field of view of the camera
        Camera.main.fieldOfView = fieldOfView;
        
        offset = new Vector3(0, height, -distance);
    }

    void Update()
    {
        if (Input.GetMouseButton(1))
        {
            // Get mouse input
            float mouseX = Input.GetAxis("Mouse X") * rotationSpeed;
            float mouseY = -Input.GetAxis("Mouse Y") * rotationSpeed;

            currentAngleX += mouseX;
            currentAngleY += mouseY;
        }
    }

    void LateUpdate()
    {
        Quaternion rotation = Quaternion.Euler(currentAngleY, currentAngleX, 0);
        Vector3 desiredPosition = target.position + rotation * offset;

        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
        transform.LookAt(target);
    }
}