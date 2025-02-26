using System;
using UnityEngine;

public class PlayerFlightSwapper : MonoBehaviour
{
    
    private PlayerController PlayerController;
    private RocketBoots RocketBootsBoost;
    private CharacterController CharacterController;
    public Camera RocketCam;
    public Camera PlayerCamThird;
    public Camera PlayerCamFirst;
    
    public GameObject CameraManager;
    
    public GameObject fireAnimation;
    
    private Rigidbody rb;
    
    private float lastSpacePressTime = 0f;
    private float spacePressTimeThreshold = 0.2f;

    private void Start()
    {
        PlayerController = transform.GetComponent<PlayerController>();
        RocketBootsBoost = transform.GetComponent<RocketBoots>();
        CharacterController = transform.GetComponent<CharacterController>();
     
        rb = transform.GetComponent<Rigidbody>();
    }
    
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
    }

    private void SwapFlightMode()
    {
        if (PlayerController.enabled)
        {
            PlayerController.enabled = false;
            RocketBootsBoost.enabled = true;
            CharacterController.enabled = false;
            // RocketCam.enabled = true;
            // CameraManager.SetActive(false);
            rb.freezeRotation = false;
            fireAnimation.SetActive(true);
        }
        else
        {
            PlayerController.enabled = true;
            RocketBootsBoost.enabled = false;
            CharacterController.enabled = true;
            // RocketCam.enabled = false;
            PlayerCamFirst.enabled = true;
            PlayerCamThird.enabled = true;
            rb.freezeRotation = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            // CameraManager.SetActive(true);
            fireAnimation.SetActive(false);
        }
    }
}
