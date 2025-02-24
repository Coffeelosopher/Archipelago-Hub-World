using System;
using UnityEngine;

public class CharacterSwapper : MonoBehaviour
{
    public GameObject plane;
    public GameObject human;
    
    private AirPlaneController flightController;
    private Rigidbody humanRigidbody;


    private void Start()
    {
        // Check if both objects are assigned
        if (plane == null || human == null)
        {
            Debug.LogError("Parent objects are not assigned in the ObjectSwapper script!");
            return;
        }
        
        flightController = plane.GetComponent<AirPlaneController>();
        humanRigidbody = human.GetComponent<Rigidbody>();
        
        // Set the initial active state
        plane.SetActive(true);
        human.SetActive(false);
    }


    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            SwapObjects();
        }
    }
    
    void SwapObjects()
    {
        // Check if both objects are assigned
        if (plane == null || human == null)
        {
            Debug.LogError("Parent objects are not assigned in the ObjectSwapper script!");
            return;
        }
        
        human.transform.position = plane.transform.position;

        // Swap the active states
        bool currentState = plane.activeSelf;
        plane.SetActive(!currentState);
        human.SetActive(currentState);
        
        
        if(plane.activeSelf)
        {
            Debug.Log("Plane is active");
            flightController.currentThrust = 0f;
        }
        else
        {
            Debug.Log("Human is active");
            humanRigidbody.linearVelocity = Vector3.zero;
            humanRigidbody.angularVelocity = Vector3.zero;
        }
    }
}