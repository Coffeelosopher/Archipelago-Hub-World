using UnityEngine;

/// <summary>
/// Controls the ship's movement and rotation in space.
/// </summary>
public class ShipController : MonoBehaviour
{
    public float thrustPower = 5f;
    public float upDownThrustPowerFactor = 0.5f;
    public float rotationSpeed = 0.5f;
    public float drag = 0.1f;
    public float angularDrag = 1.5f;

    private Rigidbody rb;

    /// <summary>
    /// Initializes the Rigidbody component and sets initial properties.
    /// </summary>
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;  // No gravity in space
        rb.linearDamping = drag;         // Apply drag for movement damping
        rb.angularDamping = angularDrag; // Apply angular drag for rotation damping
    }

    /// <summary>
    /// Updates the ship's thrust and rotation every frame.
    /// </summary>
    void Update()
    {
        HandleThrust();
        HandleRotation();
    }

    /// <summary>
    /// Handles the ship's thrust based on user input.
    /// </summary>
    void HandleThrust()
    {
        // W - Forward Thrust | S - Reverse Thrust
        if (Input.GetKey(KeyCode.W))
            rb.AddForce(transform.forward * thrustPower, ForceMode.Acceleration);
        if (Input.GetKey(KeyCode.S))
            rb.AddForce(-transform.forward * thrustPower, ForceMode.Acceleration);
        
        // Q - Downward Thrust | E - Upward Thrust
        if(Input.GetKey(KeyCode.E))
            rb.AddForce(transform.up * (thrustPower * upDownThrustPowerFactor), ForceMode.Acceleration);
        if(Input.GetKey(KeyCode.Q))
            rb.AddForce(-transform.up * (thrustPower * upDownThrustPowerFactor), ForceMode.Acceleration);
    }

    /// <summary>
    /// Handles the ship's rotation based on user input.
    /// </summary>
    void HandleRotation()
    {
        // Pitch (Pull up/down) based on local forward axis
        float pitch = 0f;
        if (Input.GetKey(KeyCode.DownArrow)) pitch = -1f;
        if (Input.GetKey(KeyCode.UpArrow)) pitch = 1f;
        rb.AddTorque(transform.right * pitch * rotationSpeed, ForceMode.Acceleration);

        // Yaw (Turn left/right) based on local up axis
        float yaw = 0f;
        if (Input.GetKey(KeyCode.A)) yaw = -1f;
        if (Input.GetKey(KeyCode.D)) yaw = 1f;
        rb.AddTorque(transform.up * yaw * rotationSpeed, ForceMode.Acceleration);

        // Roll (Tilt left/right) based on local forward axis
        float roll = 0f;
        if (Input.GetKey(KeyCode.LeftArrow)) roll = 1f;
        if (Input.GetKey(KeyCode.RightArrow)) roll = -1f;
        rb.AddTorque(transform.forward * roll * rotationSpeed, ForceMode.Acceleration);
    }
}