using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Class responsible for pausing and resuming the scene by toggling the state of rigidbodies and scripts.
/// </summary>
public class TimeStopper : MonoBehaviour
{
    /// <summary>
    /// The player GameObject.
    /// </summary>
    public GameObject Player;

    /// <summary>
    /// Toggle to check if the scene is paused.
    /// </summary>
    public bool toggleL = false;

    /// <summary>
    /// Stack to keep track of deactivated scripts.
    /// </summary>
    private Stack<MonoBehaviour> deactivatedScripts = new Stack<MonoBehaviour>();

    /// <summary>
    /// Stack to keep track of stopped rigidbodies.
    /// </summary>
    private Stack<Rigidbody> stoppedRigidbodies = new Stack<Rigidbody>();

    /// <summary>
    /// Array to store all rigidbodies in the scene.
    /// </summary>
    private Rigidbody[] allRigidbodies;

    /// <summary>
    /// Update is called once per frame. Checks for the L key press to toggle pause/resume.
    /// </summary>
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.L))
        {
            if (!toggleL)
            {
                PauseScene();
                Debug.Log("Paused scene");
                toggleL=true;
            }
            else
            {
                ResumeScene();
                Debug.Log("Resumed scene");
                toggleL=false;
            }
        }
    }
    
    /// <summary>
    /// Pauses the scene by disabling movement scripts and making rigidbodies kinematic.
    /// </summary>
    public void PauseScene()
    {
        allRigidbodies = FindObjectsOfType<Rigidbody>();

        foreach (Rigidbody rb in allRigidbodies)
        {
            if (rb.gameObject != Player)
            {
                Debug.Log("RB: " + rb.gameObject);
                DisableMovementScripts(rb.gameObject);
                rb.isKinematic = true; // Stop movement
                stoppedRigidbodies.Push(rb);
            }
        }
    }
    
    /// <summary>
    /// Disables all movement scripts on the given GameObject.
    /// </summary>
    /// <param name="obj">The GameObject whose scripts will be disabled.</param>
    public void DisableMovementScripts(GameObject obj)
    {
        MonoBehaviour[] scripts = obj.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour script in scripts)
        {
            if (script != this && script.enabled)
            {
                script.enabled = false;
                if (script.gameObject.CompareTag("Player")) continue;
                deactivatedScripts.Push(script);
            }
        }
    }

    /// <summary>
    /// Reactivates all previously deactivated scripts.
    /// </summary>
    public void ReactivateScripts()
    {
        foreach (MonoBehaviour script in deactivatedScripts)
        {
            script.enabled = true;
            Debug.Log($"Reactivated script: {script.GetType().Name} on {script.gameObject.name}");
        }
        deactivatedScripts.Clear();
    }

    /// <summary>
    /// Resumes the scene by reactivating scripts and making rigidbodies non-kinematic.
    /// </summary>
    void ResumeScene()
    {
        foreach (Rigidbody rb in stoppedRigidbodies)
        {
            rb.isKinematic = false; // Resume movement
            ReactivateScripts();
        }
        stoppedRigidbodies.Clear();
    }
}