using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEditor;

public class Menu : MonoBehaviour
{
    public GameObject Player;
    public TimeStopper ts;
    public TMP_Text analyzeButtonText;
    
    [SerializeField] private GameObject menuCanvas;

    private bool isAnalyzing = false;
    private GameObject levelMainCamera;

    /// <summary>
    /// Handles the event when the Hub button is pressed.
    /// Deactivates the menu canvas, unloads the current scene, and loads the main hub scene.
    /// </summary>
    public void onHubButton()
    {
        if (isAnalyzing) onAnalyzeButton();

        menuCanvas.SetActive(false);
        Player.SetActive(false);

        // Load hub scene first
        SceneManager.LoadSceneAsync(Global.Manager.mainHubPath, LoadSceneMode.Additive).completed += (op) =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(Global.Manager.mainHubName));

            // Unload all other scenes after setting the active scene
            UnloadAllScenesExcept(Global.Manager.mainHubName);
        };

        Time.timeScale = 1f;
    }


    /// <summary>
    /// Handles the event when the Quit button is pressed. Application.Quit() only works in the built .exe file.
    /// </summary>
    public void onQuitButton()
    {
        Application.Quit();

        #if UNITY_EDITOR
        if (UnityEditor.EditorApplication.isPlaying)
        {
            UnityEditor.EditorApplication.isPlaying = false;
        }
        #endif
    }
    
    /// <summary>
    /// Resumes the game by setting the menu canvas to inactive and setting the time scale to 1.
    /// </summary>
    public void onResumeButton()
    {
        menuCanvas.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked; 
        Cursor.visible = false;
        Time.timeScale = 1;
    }
    
    /// <summary>
    /// Handles the event when the Analyze button is pressed.
    /// Resumes the game, disables all players and cameras, and activates the main player.
    /// </summary>
    public void onAnalyzeButton()
    {
        onResumeButton();
        if (!isAnalyzing)
        {
            // DisableAllPlayers();
            
            RelocateMainPlayer();
            Player.SetActive(true);
            
            DisableLevelCameras();  
        
            ts.PauseScene();
            ts.toggleL = true;
            
            analyzeButtonText.text = "Stop Analyzing";
        }
        else
        {
            Player.SetActive(false);
            EnableLevelCamera();  
            
            ts.ResumeScene();
            ts.ReactivateScripts(ts.deactivatedPlayerScripts);
            ts.toggleL = false;
            
            analyzeButtonText.text = "Analyze";
        }
        isAnalyzing = !isAnalyzing;
    }
    
    /// <summary>
    /// Relocates the main player to a valid position.
    /// If there are other players, it sets the main player's position to the first other player's position.
    /// Otherwise, it searches for a valid position in expanding concentric circles.
    /// If no valid position is found, it moves the player up by 5 units as a fallback.
    /// </summary>
    private void RelocateMainPlayer()
    {
    GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
    foreach (GameObject p in players)
    {
        if (p != Player)
        {
            // Apply a horizontal offset (e.g., 2 units on X and Z) to position the Player around the existing one.
            Vector3 offset = new Vector3(2f, 0f, 2f); // Adjust this offset as needed
            Player.transform.position = p.transform.position + offset;
            return;
        }
    }

    // If no other player exists, search for a valid position in expanding concentric circles.
    Vector3 basePosition = Player.transform.position;
    float checkRadius = 5.0f; // Should match player's collider size
    bool positionFound = false;
    int attempts = 0;
    
    // Check positions in expanding concentric circles
    Vector3[] directions = {
        Vector3.forward, Vector3.back, 
        Vector3.left, Vector3.right,
        new Vector3(1, 0, 1).normalized,
        new Vector3(-1, 0, 1).normalized,
        new Vector3(1, 0, -1).normalized,
        new Vector3(-1, 0, -1).normalized
    };
    
    while (!positionFound && attempts < 5)
    {
        foreach (Vector3 dir in directions)
        {
            Vector3 candidatePos = basePosition + dir * (2 * attempts);
            Collider[] colliders = Physics.OverlapSphere(candidatePos, checkRadius);
        
            bool valid = true;
            foreach (Collider col in colliders)
            {
                if (!col.isTrigger && col.gameObject != Player)
                {
                    valid = false;
                    break;
                }
            }
    
            if (valid)
            {
                Player.transform.position = candidatePos;
                positionFound = true;
                break;
            }
        }
        attempts++;
    }
    
    if (!positionFound)
    {
        // Instead of elevating the player, apply a fallback horizontal offset.
        Player.transform.position += new Vector3(2f, 0f, 2f);
        Debug.Log("Used fallback position");
    }
}

    
    /// <summary>
    /// Handles the event when the Restart Level button is pressed.
    /// Deactivates the menu canvas and player, unloads the current scene, and reloads it.
    /// </summary>
    public void onRestartLevelButton()
    {
        if (isAnalyzing) onAnalyzeButton();
        
        String activeScenePath = SceneManager.GetActiveScene().path;
        String activeSceneName = Path.GetFileNameWithoutExtension(activeScenePath);
        
        menuCanvas.SetActive(false);
        Player.SetActive(false);
        
        SceneManager.UnloadSceneAsync(activeSceneName);
        SceneManager.LoadSceneAsync(activeScenePath, LoadSceneMode.Additive).completed += (op) =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(activeSceneName));
        };
        ts.deactivatedScripts.Clear();
        ts.stoppedRigidbodies.Clear();
        Time.timeScale = 1f;
    }
    
    /// <summary>
    /// Disables all game objects tagged as "Player".
    /// </summary>
    private void DisableAllPlayers()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        foreach (GameObject player in players)
        {
            player.SetActive(false);
        }
    }
    
    /// <summary>
    /// Disables all cameras tagged as "MainCamera" that are not children of the Player.
    /// Also disables the CameraManager if it exists.
    /// </summary>
    private void DisableLevelCameras()
    {
        GameObject[] cameras = GameObject.FindGameObjectsWithTag("MainCamera");
        foreach (GameObject camera in cameras)
        {
            // check if camera is child of any level of Player
            if (!camera.transform.IsChildOf(Player.transform))
            {
                if (camera.activeSelf) levelMainCamera = camera;
                camera.SetActive(false);
            }
        }
        
        // get the camera manager by name
        GameObject cameraManager = GameObject.Find("CameraManager");
        if (cameraManager != null)
        {
            cameraManager.SetActive(false);
        }
    }
    
    /// <summary>
    /// Enables the main level camera and the CameraManager if they exist.
    /// </summary>
    private void EnableLevelCamera()
    {
        levelMainCamera.SetActive(true);
        
        // get the camera manager by name
        GameObject cameraManager = GameObject.Find("CameraManager");
        if (cameraManager != null)
        {
            cameraManager.SetActive(true);
        }
    }
    
    
    /// <summary>
    /// Unloads all scenes except the specified scene.
    /// </summary>
    private void UnloadAllScenesExcept(string sceneToKeep)
    {
        List<Scene> scenesToUnload = new List<Scene>();

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.name != sceneToKeep)
            {
                scenesToUnload.Add(scene);
            }
        }

        foreach (Scene scene in scenesToUnload)
        {
            SceneManager.UnloadSceneAsync(scene);
        }
    }
}
