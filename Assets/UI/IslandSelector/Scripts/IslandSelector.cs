using UnityEngine;

public class IslandSelector : MonoBehaviour
{
    private static IslandSelector Instance { get; set; }
    
    [SerializeField] private GameObject islandSelectorCanvas;
    void Start()
    {
        // Singleton pattern to prevent duplicates of menu manager class
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }

        islandSelectorCanvas.SetActive(true); // Hide menu at start
    }

    // Update is called once per frame
    void Update()
    {
        // Listen for M key in any scene
        if (Input.GetKeyDown(KeyCode.M))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ToggleIslandSelector();
        }
    }

    private void ToggleIslandSelector()
    {
        islandSelectorCanvas.SetActive(!islandSelectorCanvas.activeSelf);
        
        if (!islandSelectorCanvas.activeSelf)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void GetAllPlayerNames()
    {
    }
}