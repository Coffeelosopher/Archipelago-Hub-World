using UnityEngine;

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
        if (Input.GetKey(KeyCode.DownArrow))
        {
            transform.Rotate(Vector3.right, -pitchSpeed * Time.deltaTime);
        }
        else if (Input.GetKey(KeyCode.UpArrow))
        {
            transform.Rotate(Vector3.right, pitchSpeed * Time.deltaTime);
        }

        // Roll control with Left and Right arrows
        if (Input.GetKey(KeyCode.LeftArrow))
        {
            transform.Rotate(Vector3.forward, rollSpeed * Time.deltaTime);
        }
        else if (Input.GetKey(KeyCode.RightArrow))
        {
            transform.Rotate(Vector3.forward, -rollSpeed * Time.deltaTime);
        }
    }

    private void ApplyMovement()
    {
        // Apply forward thrust
        rb.linearVelocity = transform.forward * (currentThrust * Time.fixedDeltaTime);
    }
}