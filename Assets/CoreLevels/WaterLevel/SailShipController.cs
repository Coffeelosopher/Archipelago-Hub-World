using UnityEngine;

public class SailShipController : MonoBehaviour
{
    [Header("Ship Movement")]
    [SerializeField] private float moveSpeed = 5f;        // Forward/backward speed
    [SerializeField] private float rotationSpeed = 100f;  // Left/right rotation speed

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;  // We control movement manually
    }

    void Update()
    {
        HandleMovement();
    }

    private void HandleMovement()
    {
        // Get input values
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        // Move forward/backward
        Vector3 forwardMovement = transform.forward * vertical * moveSpeed;
        rb.linearVelocity = new Vector3(forwardMovement.x, 0, forwardMovement.z);

        // Rotate the ship around the Y-axis
        float rotationAmount = horizontal * rotationSpeed * Time.deltaTime;
        transform.Rotate(Vector3.up, rotationAmount);
    }
}