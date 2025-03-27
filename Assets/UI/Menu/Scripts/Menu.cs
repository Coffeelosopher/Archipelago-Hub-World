using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class Menu : MonoBehaviour
{
    public GameObject Player;
    public TMP_Text analyzeButtonText;
    
    [SerializeField] private GameObject menuCanvas;

    private bool isAnalyzing = false;
    private GameObject levelMainCamera;
    
    List<GameObject> disabledCameras = new List<GameObject>();

    public void onHubButton()
    {
        if (isAnalyzing) onAnalyzeButton();

        menuCanvas.SetActive(false);
        Player.SetActive(false);

        SceneManager.LoadSceneAsync(Global.Manager.mainHubPath, LoadSceneMode.Single).completed += (op) =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(Global.Manager.mainHubName));
        };

        Time.timeScale = 1f;
    }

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

    public void onResumeButton()
    {
        // get the player object
        GameObject[] Players = GameObject.FindGameObjectsWithTag("Player");

        foreach (var Player1 in Players)
        {


            // get the camera manager object of the player, its a child of the player object
            GameObject CameraManager = Player1.transform.Find("CameraManager").gameObject;

            // get the third person camera object, its a child of the camera manager object
            GameObject ThirdPersonCamera = CameraManager.transform.Find("AstroCamThird").gameObject;

            // get the camera third person script and call the switchEnabled method
            ThirdPersonCamera.GetComponent<CameraThirdPerson>().switchEnabled();
        }

        menuCanvas.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1;
    }

    public void onAnalyzeButton()
    {
     
        
        
        onResumeButton();
        if (!isAnalyzing)
        {
            RelocateMainPlayer();
            DisableLevelCameras();
            Player.SetActive(true);
            // get the child obejct of player "CameraManager" and set it to active
            Player.transform.Find("CameraManager").gameObject.SetActive(true);
            // get the child object of CameraManager "AstroCamThird" and set it to active
            Player.transform.Find("CameraManager").Find("AstroCamThird").gameObject.SetActive(true);
            analyzeButtonText.text = "Stop Analyzing";
        }
        else
        {
            Player.SetActive(false);
            EnableLevelCamera();
            analyzeButtonText.text = "Analyze";
        }
        isAnalyzing = !isAnalyzing;
    }

    private void RelocateMainPlayer()
    {
        Vector3 offset = new Vector3(2f, 0f, 2f);
        Player.transform.position += offset;
    }

    public void onRestartLevelButton()
    {
        if (isAnalyzing) onAnalyzeButton();

        string activeSceneName = SceneManager.GetActiveScene().name;
        menuCanvas.SetActive(false);
        Player.SetActive(false);

        SceneManager.LoadSceneAsync(activeSceneName, LoadSceneMode.Single).completed += (op) =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(activeSceneName));
            Player.SetActive(true);
        };
        
        SceneManager.LoadSceneAsync(Global.Manager.menuPath, LoadSceneMode.Additive);


        Time.timeScale = 1f;
    }

    private void DisableLevelCameras()
    {
        GameObject[] cameras = GameObject.FindGameObjectsWithTag("MainCamera");
        foreach (GameObject camera in cameras)
        {
            if (!camera.transform.IsChildOf(Player.transform) && camera.activeSelf)
            {
                camera.SetActive(false);
                disabledCameras.Add(camera);
            }
        }

        GameObject cameraManager = GameObject.Find("CameraManager");
        if (cameraManager != null && cameraManager.activeSelf)
        {
            cameraManager.SetActive(false);
            disabledCameras.Add(cameraManager); 
        }
    }

    private void EnableLevelCamera()
    {
        foreach (GameObject camera in disabledCameras)
        {
            if (camera != null)
            {
                camera.SetActive(true);
            }
        }
        disabledCameras.Clear(); 
        
    }
}
