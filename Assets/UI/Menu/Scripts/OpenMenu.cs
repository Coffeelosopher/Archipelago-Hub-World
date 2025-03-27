using System;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    public static MenuManager Instance { get; private set; }

    [SerializeField] private GameObject menuCanvas;
    [SerializeField] private TMP_Text hubButtonText;
    public GameObject restartLevelButton;
    public GameObject analyzeButton;
    private GameObject PauseMenuToolTip;
    
    private GameObject Player;
    private GameObject CameraManager;
    private GameObject ThirdPersonCamera;
    private CameraThirdPerson CameraThirdPerson;

    private String activeSceneName;
    
    

    private void Awake()
    {
        // Singleton pattern to prevent duplicates of menu manager class
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            //DontDestroyOnLoad(gameObject); // Persist across scenes
        }

        menuCanvas.SetActive(false); // Hide menu at start
        PauseMenuToolTip = GameObject.Find("Pause Menu");
    }

    private void OnEnable()
    {
        PauseMenuToolTip = GameObject.Find("Pause Menu");
    }

    /// <summary>
    /// Unity's Update method called once per frame.
    /// Listens for the ESC key and toggles the menu if the ESC key is pressed
    /// while the Left Shift key is held down.
    /// </summary>
    private void Update()
    {
        // Listen for F1 key in any scene
        if (Input.GetKeyDown(KeyCode.F1))
        {
            GameObject[] Players = GameObject.FindGameObjectsWithTag("Player");

            foreach (var Player1 in Players)
            {
          
                // Get the active camera manager object, child of player
                CameraManager = Player1.transform.Find("CameraManager").gameObject;

                // Get the third person camera object, child of camera manager
                ThirdPersonCamera = CameraManager.transform.Find("AstroCamThird").gameObject;

                // Lock the camera
                Debug.Log("Locking camera");
                ThirdPersonCamera.GetComponent<CameraThirdPerson>().switchEnabled();
            }

            if (!menuCanvas.activeSelf)
            {
                activeSceneName = SceneManager.GetActiveScene().name;

                // Change displayed buttons and text according to current scene
                rearrangeButtons();
            }

            if (PauseMenuToolTip == null)
            {
                PauseMenuToolTip = GameObject.Find("Pause Menu");
            }

            if (PauseMenuToolTip != null)
            {
              PauseMenuToolTip.SetActive(false);
            }
            ToggleMenu();
        }
    }
    
    /// <summary>
    /// Toggles the visibility of the menu canvas and pauses or resumes the game.
    /// </summary>
    public void ToggleMenu()
    {
        menuCanvas.SetActive(!menuCanvas.activeSelf);
        
        Cursor.lockState = menuCanvas.activeSelf ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = menuCanvas.activeSelf;
        Time.timeScale = menuCanvas.activeSelf ? 0f : 1f;
        
    }

    /// <summary>
    /// Rearranges the buttons on the menu based on the active scene.
    /// </summary>
    private void rearrangeButtons()
    {
        bool isMainHub = activeSceneName == "MainHub";
        hubButtonText.text = isMainHub ? "Respawn" : "Back to Hub";
        restartLevelButton.SetActive(!isMainHub);
        analyzeButton.SetActive(!isMainHub);
    }
}
