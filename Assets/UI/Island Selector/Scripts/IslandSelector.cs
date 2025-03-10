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
            //DontDestroyOnLoad(gameObject); // Persist across scenes
        }

        islandSelectorCanvas.SetActive(false); // Hide menu at start
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
