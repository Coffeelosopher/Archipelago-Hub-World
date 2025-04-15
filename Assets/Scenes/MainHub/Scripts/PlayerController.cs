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
    
    [Header("Rotation Settings")]
    [Tooltip("The rotation speed of the player (only used in third-person mode).")]
    public float rotationSpeed = 5f;

    [Header("Mode")]
    [Tooltip(
        "If true, the player rotates to face the movement direction (third-person). If false, the camera controls rotation (first-person).")]
    //public bool isThirdPerson = true;
    public GameObject CameraManager;
    private CameraManager cameraManager;
    
    private CharacterController controller;
    private Vector3 velocity;
    public GameObject robot;
    private Animator Animator;
    
    private bool isMoving;
    private bool isSprinting;
    
    /// <summary>
    /// Initializes the player controller.
    /// </summary>
    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        groundMask = LayerMask.GetMask("Island");
        Animator = robot.GetComponent<Animator>();
        cameraManager = CameraManager.GetComponent<CameraManager>();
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


        if (Animator == null)
        {
            return;
        }
        AnimatorStateInfo currentState = Animator.GetCurrentAnimatorStateInfo(0);
        if (!currentState.IsName("crashing"))
        {
            HandleMovement();
        }
        HandleGravityAndJump();
        Animator.SetBool("isWalking", isMoving && !isSprinting);
        Animator.SetBool("isRunning", isMoving && isSprinting);
        Animator.SetFloat("velocityY", velocity.y);
    }

    /// <summary>
    /// Handles the player's movement and (if in third-person mode) rotation.
    /// </summary>
    void HandleMovement()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        // Calculate movement direction relative to the camera.
        Vector3 moveDirection = new Vector3(x, 0, z);
        moveDirection = Camera.main.transform.TransformDirection(moveDirection);
        moveDirection.y = 0;
        moveDirection.Normalize();

        // In third-person mode, rotate the player to face the movement direction.
        if (cameraManager.isThirdPerson && moveDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
        // In first-person mode, the camera handles rotation, so no auto-rotation here.

        // Move the player.
        isSprinting = Input.GetKey(KeyCode.LeftShift);
        float currentSpeed = isSprinting ? sprintSpeed : speed;
        controller.Move(moveDirection * currentSpeed * Time.deltaTime);
        
        // Update movement state.
        isMoving = moveDirection.magnitude > 0;
        isSprinting = Input.GetKey(KeyCode.LeftShift);
    }

    /// <summary>
    /// Handles the player's gravity and jumping mechanics.
    /// </summary>
    void HandleGravityAndJump()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
        
        if (isGrounded && velocity.y < 0)
        {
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
