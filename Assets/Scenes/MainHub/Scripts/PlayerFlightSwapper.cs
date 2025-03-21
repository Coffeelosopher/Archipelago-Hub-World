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
    
    private AudioSource audioSource;

    /// <summary>
    /// Initializes the component references.
    /// </summary>
    private void Start()
    {
        PlayerController = transform.GetComponent<PlayerController>();
        RocketBoots = transform.GetComponent<RocketBoots>();
        CharacterController = transform.GetComponent<CharacterController>();
     
        rb = transform.GetComponent<Rigidbody>();
        if (robot != null)
        {
            Animator = robot.GetComponent<Animator>();
        }
        
        audioSource = GetComponent<AudioSource>();
        
        //janky solution to a janky problem (jetpack being weird on startup)
        RocketCam.SetActive(false);
        RocketBoots.enabled = false;
        CharacterController.enabled = true;
        rb.freezeRotation = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        fireAnimation.SetActive(false);
        if (audioSource != null) 
        {
            audioSource.Stop();
        }

        // SwapFlightMode();
    }
    
    /// <summary>
    /// Handles input and ground check each frame.
    /// </summary>
    void Update()
    {
        if (Animator !=null)
        {
            Animator.SetBool("isFalling", !isGrounded && !Animator.GetBool("isHovering"));
        }

        // Change on double space bar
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
            Animator.SetTrigger("isGrounding");
        }
    }
    
    /// <summary>
    /// Swaps between flight mode and ground movement mode.
    /// </summary>
    public void SwapFlightMode()
    {
        if (PlayerController.enabled)
        {
            PlayerController.enabled = false;
            RocketBoots.enabled = true;
            CharacterController.enabled = false;
            rb.freezeRotation = false;
            fireAnimation.SetActive(true);
            Animator.SetFloat("velocityY", 0);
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
            // Stop jetpack sound
            audioSource.Stop();
        }
    }
}
