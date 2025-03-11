using System.IO;
using UnityEngine;
using System.Collections.Generic;

public class IslandSelector : MonoBehaviour
{
    private static IslandSelector Instance { get; set; }
    
    public GameObject playerButtonPrefab;
    public GameObject islandButtonPrefab;
    
    public static readonly string AppDataPath = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "Archipelago");
    private static readonly string _jsonAssetDatabasePath = Path.Combine(AppDataPath, "gitmanager", "localRepo.json");
    
    [SerializeField] private GameObject islandSelectorCanvas;
    [SerializeField] private GameObject scrollViewContentPlayers;
    [SerializeField] private GameObject scrollViewContentIslands;
    
    private Dictionary<string, List<string>> _playersAndWorlds;
    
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

        _playersAndWorlds = ExtractPlayersAndWorlds();
        
        // Add player buttons to the scroll view
        foreach (string player in _playersAndWorlds.Keys)
        {
            AddPlayerButton(player);
        }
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
    
    private void AddPlayerButton(string playerName)
    {
        // Create a new player button
        GameObject playerButton = Instantiate(playerButtonPrefab, scrollViewContentPlayers.transform);
        playerButton.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = playerName;
    }
    
    public Dictionary<string, List<string>> ExtractPlayersAndWorlds()
    {
        // Initialize the dictionary to store players and their worlds
        Dictionary<string, List<string>> playersAndWorlds = new Dictionary<string, List<string>>();

        // Check if the JSON file exists
        if (!File.Exists(_jsonAssetDatabasePath))
        {
            Debug.LogError($"JSON file not found at: {_jsonAssetDatabasePath}");
            return playersAndWorlds; // Return an empty dictionary
        }

        try
        {
            // Read the JSON file
            string jsonContent = File.ReadAllText(_jsonAssetDatabasePath);

            // Deserialize the JSON into a UsersWrapper object
            UsersWrapper wrapper = JsonUtility.FromJson<UsersWrapper>(jsonContent);

            // Check if the deserialized data is valid
            if (wrapper != null && wrapper.Users != null)
            {
                // Iterate through each user in the Users array
                foreach (UserData user in wrapper.Users)
                {
                    // Add the username and their worlds to the dictionary
                    playersAndWorlds[user.Username] = new List<string>(user.Worlds);
                }
            }
            else
            {
                Debug.LogError("Invalid JSON data or no users found.");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Failed to parse JSON file: {ex.Message}");
        }

        // Return the populated dictionary
        return playersAndWorlds;
    }
    
    [System.Serializable]
    public class UserData
    {
        public string Username;
        public string[] Worlds;
    }
    
    [System.Serializable]
    public class UsersWrapper
    {
        public UserData[] Users;
    }
}

