using UnityEngine;

public class SailCameraFollower : MonoBehaviour
{
    public Transform target;
    public float distance = 10f;
    public float height = 0.2f;
    public float smoothSpeed = 0.125f;
    public float rotationSpeed = 5f;

    private Vector3 offset;
    private float currentAngleX = 0f;
    private float currentAngleY = 30f;
    private bool isRotating = false;

    void Start()
    {
        offset = new Vector3(0, height, -distance);
    }

    void Update()
    {
        if (Input.GetMouseButton(1))
        {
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