using System;
using System.Collections.Generic;
using UnityEngine;

public class TimeStopper : MonoBehaviour
{
    public GameObject Player;

    
    private bool toggleL = false;
    private Stack<MonoBehaviour> deactivatedScripts = new Stack<MonoBehaviour>();
    private Stack<Rigidbody> stoppedRigedbodies = new Stack<Rigidbody>();
    private Rigidbody[] allRigidbodies;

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


    void PauseScene() {
        allRigidbodies = FindObjectsOfType<Rigidbody>();

        foreach (Rigidbody rb in allRigidbodies) {
            if (rb.gameObject != Player) {
                Debug.Log("RB: " + rb.gameObject);
                DisableMovementScripts(rb.gameObject);
                rb.isKinematic = true; // Bewegung stoppen
                stoppedRigedbodies.Push(rb);
            }
        }
    }
    
    public void DisableMovementScripts(GameObject obj) {
        MonoBehaviour[] scripts = obj.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour script in scripts) {
            if (script != this) { // Nicht sich selbst deaktivieren
                script.enabled = false;
                deactivatedScripts.Push(script);
            }
        }
    }

    public void ReactivateScripts()
    {
        foreach (MonoBehaviour script in deactivatedScripts)
        {
            script.enabled = true;
            Debug.Log($"Reactivated script: {script.GetType().Name} on {script.gameObject.name}");
        }
        deactivatedScripts.Clear();
    }


    void ResumeScene() {
        foreach (Rigidbody rb in stoppedRigedbodies) {
            rb.isKinematic = false; // Bewegung fortsetzen
            ReactivateScripts();
        }
        stoppedRigedbodies.Clear();
    }
}