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

    private String activeSceneName;
    
    // Variables for shift key press detection to open menu
    private float lastShiftPressTime = 0f;
    private const float shiftPressTimeThreshold = 0.01f;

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
        // Listen for ESC key in any scene
        if (Input.GetKey(KeyCode.LeftShift))
        {
            lastShiftPressTime = Time.time;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            float timeSinceLastPress = Time.time - lastShiftPressTime;
            if (!(timeSinceLastPress <= shiftPressTimeThreshold)) return;
            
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
