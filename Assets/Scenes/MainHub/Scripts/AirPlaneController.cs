using UnityEngine;


/// <summary>
/// Controls the behavior of a simple airplane, including thrust, pitch, roll, and yaw.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class SimplePlaneController : MonoBehaviour
{
    private Rigidbody rb;

    [Header("Thrust Settings")]
    public float minThrust = 600f;
    public float maxThrust = 1200f;
    public float thrustChangeSpeed = 400f;
    public float currentThrust;

    [Header("Control Settings")]
    public float pitchSpeed = 300f;
    public float rollSpeed = 300f;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false; // Disable gravity for simplified control
        currentThrust = minThrust;
    }

    void Update()
    {
        HandleInput();
    }

    void FixedUpdate()
    {
        ApplyMovement();
    }

    /// <summary>
    /// Handles the user input for controlling the airplane.
    /// </summary>
    private void HandleInput()
    {
        // Adjust thrust with W and S keys
        if (Input.GetKey(KeyCode.W))
        {
            currentThrust += thrustChangeSpeed * Time.deltaTime;
        }
        else if (Input.GetKey(KeyCode.S))
        {
            currentThrust -= thrustChangeSpeed * Time.deltaTime;
        }
        currentThrust = Mathf.Clamp(currentThrust, minThrust, maxThrust);

        // Pitch control with Up and Down arrows
        float pitch = 0f;
        if (Input.GetKey(KeyCode.DownArrow))
        {
            pitch = -pitchSpeed * Time.deltaTime;
        }
        else if (Input.GetKey(KeyCode.UpArrow))
        {
            pitch = pitchSpeed * Time.deltaTime;
        }

        // Roll control with Left and Right arrows
        float roll = 0f;
        if (Input.GetKey(KeyCode.LeftArrow))
        {
            roll = rollSpeed * Time.deltaTime;
        }
        else if (Input.GetKey(KeyCode.RightArrow))
        {
            roll = -rollSpeed * Time.deltaTime;
        }

        // Apply pitch and roll
        transform.Rotate(Vector3.right, pitch);
        transform.Rotate(Vector3.forward, roll);

        // Yaw control with A and D keys
        if (Input.GetKey(KeyCode.A))
        {
            transform.Rotate(Vector3.up, (float)(-rollSpeed * 0.3) * Time.deltaTime);
        }
        else if (Input.GetKey(KeyCode.D))
        {
            transform.Rotate(Vector3.up, (float)(rollSpeed * 0.3) * Time.deltaTime);
        }
    }

    /// <summary>
    /// Applies the movement to the airplane based on the current thrust.
    /// </summary>
    private void ApplyMovement()
    {
        // Apply forward thrust
        rb.linearVelocity = transform.forward * (currentThrust * Time.fixedDeltaTime);
    }
}