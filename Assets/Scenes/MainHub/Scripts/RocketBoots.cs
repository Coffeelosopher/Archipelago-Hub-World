using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RocketBoots : MonoBehaviour
{
    [Header("Thrust Settings")]
    [Tooltip("Force applied when moving normally.")]
    public float thrustForce = 50f;
    [Tooltip("Additional force applied when boosting (holding Shift).")]
    public float boostThrustForce = 200f;
    [Tooltip("Maximum speed allowed.")]
    public float maxSpeed = 100f;

    [Header("Rotation Settings")]
    [Tooltip("Mouse sensitivity for rotation in third-person mode.")]
    public float rotationSpeed = 3f;
    [Tooltip("How quickly the player’s rotation resets when not boosting.")]
    public float rotationResetSpeed = 5f;
    public float mouseSensitivity = 5f;

    public GameObject player;

    public GameObject robot;
    private Animator Animator;

    [Header("Camera Reference")]
    [Tooltip("Assign the first-person camera (the same one that runs RocketCamera).")]
    public Transform firstPersonCamera;

    private Rigidbody rb;
    private bool isBoosting = false;
    private Quaternion targetRotation;
    private float yaw = 0f;
    private float pitch = 0f;

    /// <summary>
    /// Initializes the RocketBoots component.
    /// </summary>
    private void Start()
    {
        rb = player.GetComponent<Rigidbody>();
        rb.linearDamping = 1.2f;
        rb.angularDamping = 1.2f;
        targetRotation = transform.rotation;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Animator = robot.GetComponent<Animator>();
    }

    /// <summary>
    /// Updates the RocketBoots component every frame.
    /// </summary>
    private void Update()
    {
        // Determine boosting state (Shift held = boosting)
        isBoosting = Input.GetKey(KeyCode.LeftShift);

        if (isBoosting)
        {
            // *** BOOST MODE ***
            // *** First-person mouse control while boosting ***
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, -90f, 90f);

            Quaternion newRotation = Quaternion.Euler(pitch, yaw, 0);
            transform.rotation = newRotation;
            Animator.SetBool("isWalking", false);
            Animator.SetBool("isRunning", false);
            Animator.SetBool("isFlying", true);
            Animator.SetBool("isHovering", false);
        }
        else
        {
            // *** THIRD-PERSON MODE ***
            // Allow free mouse look using WASD movement.
            float yaw = Input.GetAxis("Mouse X") * rotationSpeed;
            float pitch = -Input.GetAxis("Mouse Y") * rotationSpeed;
            transform.Rotate(pitch, yaw, 0, Space.Self);

            // Optionally force the rocket to remain upright by resetting pitch & roll.
            targetRotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationResetSpeed);

            Animator.SetBool("isWalking", false);
            Animator.SetBool("isRunning", false);
            Animator.SetBool("isFlying", false);
            Animator.SetBool("isHovering", true);
        }
    }

    /// <summary>
    /// Updates the RocketBoots component at a fixed time interval.
    /// </summary>
    private void FixedUpdate()
    {
        if (isBoosting)
        {
            // *** BOOST MODE MOVEMENT ***
            // Only add forward thrust (boost) when Shift is held.
            rb.AddForce(transform.forward * boostThrustForce, ForceMode.Acceleration);
        }
        else
        {
            // *** NORMAL MOVEMENT ***
            // WASD (plus vertical keys) control movement.
            Vector3 thrustDirection = Vector3.zero;
            if (Input.GetKey(KeyCode.W))
                thrustDirection += transform.forward;
            if (Input.GetKey(KeyCode.S))
                thrustDirection -= transform.forward;
            if (Input.GetKey(KeyCode.A))
                thrustDirection -= transform.right;
            if (Input.GetKey(KeyCode.D))
                thrustDirection += transform.right;
            if (Input.GetKey(KeyCode.Space))
                thrustDirection += transform.up;
            if (Input.GetKey(KeyCode.LeftControl))
                thrustDirection -= transform.up;

            if (thrustDirection != Vector3.zero)
            {
                thrustDirection.Normalize();
                rb.AddForce(thrustDirection * thrustForce, ForceMode.Acceleration);
            }
        }

        // Clamp velocity so the player doesn’t accelerate indefinitely.
        if (rb.linearVelocity.magnitude > maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }
    }
}