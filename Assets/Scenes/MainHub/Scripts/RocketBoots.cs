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
    public Transform target;

    public GameObject robot;
    private Animator Animator;
    
    [Header("Camera Reference")]
    [Tooltip("Assign the rocketCam.")]
    public Camera RocketCam;
    public GameObject CameraManager;

    private Rigidbody rb;
    private bool isBoosting = false;
    private Quaternion targetRotation;
    private float yaw = 0f;
    private float pitch = 0f;

    public Vector3 firstPersonOffset = new Vector3(0, 1.5f, 0);
    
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

    private void Update()
    {
        // Determine boosting state (Shift held = boosting)
        isBoosting = Input.GetKey(KeyCode.LeftShift);

        if (isBoosting)
        {
            // *** BOOST MODE ***
            RocketCam.enabled = true;
            CameraManager.SetActive(false);
            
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
            RocketCam.enabled = false;
            CameraManager.SetActive(true);
            
            // Allow free mouse look using WASD movement.
            // float yaw = Input.GetAxis("Mouse X") * rotationSpeed;
            // transform.Rotate(0, yaw, 0, Space.Self);

            // Optionally force the rocket to remain upright by resetting pitch & roll.
            // targetRotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            // transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationResetSpeed);
            
            Animator.SetBool("isWalking", false);
            Animator.SetBool("isRunning", false);
            Animator.SetBool("isFlying", false);
            Animator.SetBool("isHovering", true);
        }
    }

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
            
            // Get horizontal (flat) directions from the current transform, so the 
            // player doesn't move up or down when looking up or down.
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 flatRight = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;

            if (Input.GetKey(KeyCode.W))
                thrustDirection += flatForward;
            if (Input.GetKey(KeyCode.S))
                thrustDirection -= flatForward;
            if (Input.GetKey(KeyCode.A))
                thrustDirection -= flatRight;
            if (Input.GetKey(KeyCode.D))
                thrustDirection += flatRight;
            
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
