using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Menu : MonoBehaviour
{
    
    public GameObject Player;
    public TimeStopper ts;
    
    [SerializeField] private GameObject menuCanvas;
    /// <summary>
    /// Handles the event when the Hub button is pressed.
    /// Deactivates the menu canvas, unloads the current scene, and loads the main hub scene.
    /// </summary>
    public void onHubButton()
    {
        menuCanvas.SetActive(false);
        Player.SetActive(false);
        
        SceneManager.UnloadSceneAsync(SceneManager.GetActiveScene().name);
        SceneManager.LoadSceneAsync(Global.Manager.mainHubPath, LoadSceneMode.Additive).completed += (op) =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(Global.Manager.mainHubName));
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
        // DisableAllPlayers();
        DisableAllCameras();   

        RelocateMainPlayer();
        Player.SetActive(true);
    
        ts.PauseScene();
        ts.toggleL = true;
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
        foreach (GameObject player in players)
        {
            if (player != Player)
            {
                Player.transform.position = players[0].transform.position;
                return;
            }
        }
        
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
            Player.transform.position += Vector3.up * 5f; // Fallback to elevated position
            Debug.Log("Used fallback position");
        }
    }
    
    /// <summary>
    /// Handles the event when the Restart Level button is pressed.
    /// Deactivates the menu canvas and player, unloads the current scene, and reloads it.
    /// </summary>
    public void onRestartLevelButton()
    {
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
    /// Disables all cameras except those that are children of the Player object.
    /// Also disables the CameraManager if it exists.
    /// </summary>
    private void DisableAllCameras()
    {
        GameObject[] cameras = GameObject.FindGameObjectsWithTag("MainCamera");
        foreach (GameObject camera in cameras)
        {
            // check if camera is child of any level of Player
            if (camera.transform.IsChildOf(Player.transform))
            {
                camera.SetActive(true);
            }
            else
            {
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
}
