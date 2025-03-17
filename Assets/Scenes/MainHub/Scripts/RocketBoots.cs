using UnityEngine;

/// <summary>
/// The RocketBoots class handles the movement and animation of the player character
/// when using rocket boots, including normal and boost modes.
/// </summary>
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
    [Tooltip("How quickly the player’s rotation resets when not boosting.")]
    public float rotationResetSpeed = 5f;

    public GameObject player;
    public GameObject robot;
    private Animator Animator;

    [Header("Camera Reference")]
    [Tooltip("Assign the rocketCam.")]
    public GameObject RocketCam;
    public GameObject CameraManager;

    private Rigidbody rb;
    private bool isBoosting = false;
    private Quaternion targetRotation;
    
    private AudioSource audioSource;
    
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
    
    // Initialize AudioSource
    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }
    
    // Play jetpack sound when object becomes active
    private void OnEnable()
    {
        if (audioSource != null)
        {
            audioSource.Play();
        }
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
            // Switch to rocket camera when boosting.
            RocketCam.SetActive(true);
            CameraManager.SetActive(false);

            Animator.SetBool("isWalking", false);
            Animator.SetBool("isRunning", false);
            Animator.SetBool("isFlying", true);
            Animator.SetBool("isHovering", false);
            Animator.SetBool("isFalling", false);
        }
        else
        {
            // Switch back to the last active camera when not boosting.
            RocketCam.SetActive(false);
            CameraManager.SetActive(true);

            Animator.SetBool("isWalking", false);
            Animator.SetBool("isRunning", false);
            Animator.SetBool("isFlying", false);
            Animator.SetBool("isHovering", true);
            Animator.SetBool("isFalling", false);
        }
        
        // Rotate the player to where the mouse looks:
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        // Create a horizontal plane at the player's position.
        Plane plane = new Plane(Vector3.up, player.transform.position);
        if (plane.Raycast(ray, out float distance))
        {
            Vector3 hitPoint = ray.GetPoint(distance);
            Vector3 direction = hitPoint - player.transform.position;
            direction.y = 0; // Lock rotation to the horizontal plane.
            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                player.transform.rotation = Quaternion.Slerp(player.transform.rotation, targetRotation, rotationResetSpeed * Time.deltaTime);
            }
        }
    }

    /// <summary>
    /// Updates the RocketBoots component at a fixed time interval.
    /// </summary>
    private void FixedUpdate()
    {
        if (isBoosting)
        {
            // Only add forward thrust (boost) when Shift is held.
            rb.AddForce(RocketCam.transform.forward * boostThrustForce, ForceMode.Acceleration);
        }
        else
        {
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
