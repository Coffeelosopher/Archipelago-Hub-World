using System;
using UnityEngine;


/// <summary>
/// Manages the swapping between player flight modes and ground movement.
/// </summary>
public class PlayerFlightSwapper : MonoBehaviour
{
    
    public PlayerController PlayerController;
    public RocketBoots RocketBootsBoost;
    public CharacterController CharacterController;
    public Camera RocketCam;
    public Camera PlayerCamThird;
    public Camera PlayerCamFirst;
    
    public GameObject CameraManager;
    
    public GameObject fireAnimation;
    
    public Transform groundCheck;
    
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
        RocketBootsBoost = transform.GetComponent<RocketBoots>();
        CharacterController = transform.GetComponent<CharacterController>();
     
        rb = transform.GetComponent<Rigidbody>();
    }
    
    /// <summary>
    /// Handles input and ground check each frame.
    /// </summary>
    void Update()
    {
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
            RocketBootsBoost.enabled = true;
            CharacterController.enabled = false;
            RocketCam.enabled = true;
            CameraManager.SetActive(false);
            rb.freezeRotation = false;
            fireAnimation.SetActive(true);
        }
        else
        {
            PlayerController.enabled = true;
            RocketBootsBoost.enabled = false;
            CharacterController.enabled = true;
            RocketCam.enabled = false;
            PlayerCamFirst.enabled = true;
            PlayerCamThird.enabled = true;
            rb.freezeRotation = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            CameraManager.SetActive(true);
            fireAnimation.SetActive(false);
        }
    }
}
