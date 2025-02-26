using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float speed = 8f;
    public float sprintSpeed = 16f;
    public float jumpHeight = 2f;
    public float gravity = 9.81f;
    public bool isGrounded = true;

    [Header("Ground Check Settings")]
    [Tooltip("Transform at the player's feet used for ground detection")]
    public Transform groundCheck;

    [Tooltip("Radius of the sphere for ground detection")]
    public float groundDistance = 0.4f;

    [Tooltip("LayerMask that defines what is considered ground")]
    public LayerMask groundMask;

    private CharacterController controller;
    private Vector3 velocity;

    public GameObject robot;

    private Animator Animator;
    
    private RocketBoots RocketBootsBoost;
    private Rigidbody rb;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        groundMask = LayerMask.GetMask("Island");
        Animator = robot.GetComponent<Animator>();
     
        RocketBootsBoost = transform.GetComponent<RocketBoots>();
        rb = transform.GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        RocketBootsBoost.enabled = false;
    }

    void Update()
    {
        HandleMovement();
        HandleGravityAndJump();
    }
    
    void HandleMovement()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        
        // Check if the Shift key is pressed for sprinting
        float currentSpeed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : speed;

        Vector3 move = transform.right * x + transform.forward * z;
        controller.Move(move * currentSpeed * Time.deltaTime);
        
        // Set animator bools
        bool isMoving = x != 0 || z != 0;
        bool isSprinting = Input.GetKey(KeyCode.LeftShift);
        Animator.SetBool("isWalking", isMoving && !isSprinting);
        Animator.SetBool("isRunning", isMoving && isSprinting);
        Animator.SetBool("isFlying", false);
        Animator.SetBool("isHovering", false);
    }

    void HandleGravityAndJump()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);

        if (isGrounded && velocity.y < 0)
        {
            // Ensure a slight downward velocity so that the character remains grounded.
            velocity.y = -2f;
        }

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * 2f * gravity);
        }

        velocity.y -= gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    // For visualization in the editor.
    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundDistance);
        }
    }
}