using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// Controls the player's movement, jumping, and gravity handling.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("The normal movement speed of the player.")]
    public float speed = 8f;

    [Tooltip("The sprinting speed of the player.")]
    public float sprintSpeed = 16f;

    [Tooltip("The height the player can jump.")]
    public float jumpHeight = 2f;
    public float gravity = 9.81f;

    [Tooltip("Indicates if the player is grounded.")]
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
    private bool isMoving;
    private bool isSprinting;
    private bool isJumping;
    private Vector3 lastMovement;

    /// <summary>
    /// Initializes the player controller.
    /// </summary>
    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        groundMask = LayerMask.GetMask("Island");
        if (robot != null)
        {
            Animator = robot.GetComponent<Animator>();
        }
        else
        {
            //Debug.LogError("Robot GameObject is not assigned in the PlayerController script.");
        }
        
    }

    private void OnEnable()
    {
        velocity.y = 0;
    }
    
    /// <summary>
    /// Updates the player controller every frame.
    /// </summary>
    void Update()
    {
        if (Animator != null)
        {
            AnimatorStateInfo currentState = Animator.GetCurrentAnimatorStateInfo(0);
            if (!currentState.IsName("crashing"))
            {
                HandleMovement();
            }

            ;
            HandleGravityAndJump();
            Animator.SetBool("isWalking", isMoving && !isSprinting);
            Animator.SetBool("isRunning", isMoving && isSprinting);
            Animator.SetFloat("velocityY", velocity.y);
        }
    }

    /// <summary>
    /// Handles the player's movement and updates the animator.
    /// </summary>
    void HandleMovement()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        // Check if the Shift key is pressed for sprinting
        float currentSpeed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : speed;

        Vector3 move = transform.right * x + transform.forward * z;
        controller.Move(move * currentSpeed * Time.deltaTime);
        

        // Set animator bools
        isMoving = x != 0 || z != 0;
        isSprinting = Input.GetKey(KeyCode.LeftShift);
        Animator.SetBool("isFlying", false);
        Animator.SetBool("isHovering", false);
    }

    /// <summary>
    /// Handles the player's gravity and jumping mechanics.
    /// </summary>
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
            Animator.SetTrigger(isMoving ? "isWalkJumping" : "isStandJumping");
        }
        
        Animator.SetBool("isFlying", false);
        Animator.SetBool("isHovering", false);
        
        velocity.y -= gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    /// <summary>
    /// Draws gizmos in the editor for visualization.
    /// </summary>
    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundDistance);
        }
    }
}