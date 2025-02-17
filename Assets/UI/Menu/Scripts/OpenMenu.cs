using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    public static MenuManager Instance { get; private set; }

    [SerializeField] private GameObject menuCanvas;
    [SerializeField] private TMP_Text hubButtonText;
    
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
            DontDestroyOnLoad(gameObject); // Persist across scenes
        }

        menuCanvas.SetActive(false); // Hide menu at start
    }

    private void Update()
    {
        // Listen for ESC key in any scene
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (SceneManager.GetActiveScene().name == "SampleScene")
            {
                hubButtonText.text = "Respawn";
            }
            else
            {
                hubButtonText.text = "Back to Hub";
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ToggleMenu();
        }
    }

    public void ToggleMenu()
    {
        menuCanvas.SetActive(!menuCanvas.activeSelf);
        Time.timeScale = menuCanvas.activeSelf ? 0f : 1f; // Pause game
    }
}
