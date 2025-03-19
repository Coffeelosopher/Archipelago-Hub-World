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
    
    private AudioSource audioSource;

    private void Start()
    {
        rb = player.GetComponent<Rigidbody>();
        rb.linearDamping = 1.2f;
        rb.angularDamping = 1.2f;
        
        // Prevent physics from rotating player randomly
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Animator = robot.GetComponent<Animator>();
    }
    
    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }
    
    private void OnEnable()
    {
        if (audioSource != null)
        {
            audioSource.Play();
        }
    }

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

            // Rotate player to match RocketCam exactly.
            player.transform.rotation = Quaternion.Slerp(
                player.transform.rotation,
                RocketCam.transform.rotation,
                rotationResetSpeed * Time.deltaTime
            );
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
        
        // --- Rotate the player to where the mouse looks ---
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        if (isBoosting)
        {
            // When boosting, use a point far along the ray so vertical differences are preserved.
            Vector3 hitPoint = ray.GetPoint(100f);
            Vector3 direction = hitPoint - player.transform.position;
            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion lookRotation = Quaternion.LookRotation(direction.normalized);
                player.transform.rotation = Quaternion.Slerp(
                    player.transform.rotation,
                    lookRotation,
                    rotationResetSpeed * Time.deltaTime
                );
            }
        }
        else
        {
            // When not boosting, restrict rotation to the horizontal plane.
            Plane plane = new Plane(Vector3.up, player.transform.position);
            if (plane.Raycast(ray, out float distance))
            {
                Vector3 hitPoint = ray.GetPoint(distance);
                Vector3 direction = hitPoint - player.transform.position;
                direction.y = 0; // lock rotation to horizontal
                if (direction.sqrMagnitude > 0.0001f)
                {
                    Quaternion lookRotation = Quaternion.LookRotation(direction.normalized);
                    player.transform.rotation = Quaternion.Slerp(
                        player.transform.rotation,
                        lookRotation,
                        rotationResetSpeed * Time.deltaTime
                    );
                }
            }
            else
            {
                // Fallback: if the ray doesn't hit the horizontal plane,
                // use the camera's forward vector projected onto the horizontal plane.
                Vector3 camForward = Camera.main.transform.forward;
                camForward.y = 0;
                if (camForward.sqrMagnitude > 0.0001f)
                {
                    Quaternion lookRotation = Quaternion.LookRotation(camForward.normalized);
                    player.transform.rotation = Quaternion.Slerp(
                        player.transform.rotation,
                        lookRotation,
                        rotationResetSpeed * Time.deltaTime
                    );
                }
            }
        }
        // --------------------------------------------------
    }

    private void FixedUpdate()
    {
        if (isBoosting)
        {
            // Apply a small x rotation to the player when boosting so that the player constantly looks down more.
            player.transform.Rotate(Vector3.right * 0.121f);
       
            // Move in the direction the camera is looking, including up/down.
            rb.AddForce(RocketCam.transform.forward * boostThrustForce, ForceMode.Acceleration);
        }
        else
        {
            // WASD (plus vertical keys) control movement.
            Vector3 thrustDirection = Vector3.zero;
            
            // Get horizontal (flat) directions from the current transform so that the 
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
