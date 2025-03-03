using System;
using UnityEngine;
using UnityEngine.Serialization;


/// <summary>
/// Manages the swapping between player flight modes and ground movement.
/// </summary>
public class PlayerFlightSwapper : MonoBehaviour
{
    public PlayerController PlayerController;
    public RocketBoots RocketBoots;
    public CharacterController CharacterController;
    public GameObject RocketCam;
    public Camera PlayerCamThird;
    public Camera PlayerCamFirst;
    
    public GameObject CameraManager;
    public GameObject fireAnimation;
    
    public Transform groundCheck;
    public GameObject robot;
    public Transform player;
    private Animator Animator;
    
    private Rigidbody rb;
    private bool isGrounded;
    
    public LayerMask groundMask;
    public float groundDistance = 0.4f;
    
    private float lastSpacePressTime = 0f;
    private float spacePressTimeThreshold = 0.2f;

    /// <summary>
    /// Initializes the component references.
    /// </summary>
    private void Start()
    {
        PlayerController = transform.GetComponent<PlayerController>();
        RocketBoots = transform.GetComponent<RocketBoots>();
        CharacterController = transform.GetComponent<CharacterController>();
     
        rb = transform.GetComponent<Rigidbody>();
        Animator = robot.GetComponent<Animator>();
    }
    
    /// <summary>
    /// Handles input and ground check each frame.
    /// </summary>
    void Update()
    {
        // Change on double space bar
        Animator.SetBool("isFalling", !isGrounded && !(Animator.GetBool("isHovering") || Animator.GetBool("isFlying")));
        // if (Animator.GetBool("isFalling"))
        // {
        //     player.rotation = Quaternion.Euler(90, player.eulerAngles.y, 0);
        // }
        // else
        // {
        //     player.rotation = Quaternion.Euler(0, player.eulerAngles.y, 0);
        // }
        
        if (Input.GetKeyDown(KeyCode.Space))
        {
            float timeSinceLastPress = Time.time - lastSpacePressTime;
            if (timeSinceLastPress <= spacePressTimeThreshold)
            {
                SwapFlightMode();
            }
            lastSpacePressTime = Time.time;
        }
        HandleGroundCheck();
    }

    /// <summary>
    /// Checks if the player is grounded and swaps flight mode if necessary.
    /// </summary>
    void HandleGroundCheck()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
        
        if (isGrounded && !PlayerController.enabled)
        {
            SwapFlightMode();
            RocketCam.SetActive(false);
            CameraManager.SetActive(true);
            
        }
    }
    
    /// <summary>
    /// Swaps between flight mode and ground movement mode.
    /// </summary>
    private void SwapFlightMode()
    {
        if (PlayerController.enabled)
        {
            PlayerController.enabled = false;
            RocketBoots.enabled = true;
            CharacterController.enabled = false;
            rb.freezeRotation = false;
            fireAnimation.SetActive(true);
        }
        else
        {
            PlayerController.enabled = true;
            RocketBoots.enabled = false;
            CharacterController.enabled = true;
            PlayerCamFirst.enabled = true;
            PlayerCamThird.enabled = true;
            rb.freezeRotation = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            fireAnimation.SetActive(false);
        }
    }
}
