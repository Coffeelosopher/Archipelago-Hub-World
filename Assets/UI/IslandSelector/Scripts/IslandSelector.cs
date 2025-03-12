using System.IO;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UI;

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
    
    private static Dictionary<string, List<string>> _playersAndWorlds;

    private static string _selectedPlayerName;
    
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

        _playersAndWorlds = ExtractPlayersAndWorlds();  // Extract players and their worlds from the JSON file
        _selectedPlayerName = _playersAndWorlds.Keys.First();  // Set the first player in the list as the active player
        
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
        
        // Get the Button component from the instantiated prefab
        Button buttonComponent = playerButton.GetComponent<Button>();

        // Add a listener to the button's onClick event
        if (buttonComponent != null)
        {
            buttonComponent.onClick.AddListener(() => OnPlayerButtonClicked(playerName));
        }
        else
        {
            Debug.LogError("Button component not found on the player button prefab.");
        }
    }
    
    private void OnPlayerButtonClicked(string playerName)
    {
        _selectedPlayerName = playerName; // Set the selected player name
        
        // Clear the islands scroll view
        foreach (Transform child in scrollViewContentIslands.transform)
        {
            Destroy(child.gameObject);
        }

        // Add island buttons to the scroll view
        foreach (string world in _playersAndWorlds[_selectedPlayerName])
        {
            AddIslandButton(world);
        }
    }
    
    private void AddIslandButton(string worldName)
    {
        // Create a new island button
        GameObject islandButton = Instantiate(islandButtonPrefab, scrollViewContentIslands.transform);
        islandButton.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = worldName;
        
        // Get the Button component from the instantiated prefab
        Button buttonComponent = islandButton.GetComponent<Button>();

        // Add a listener to the button's onClick event
        if (buttonComponent != null)
        {
            buttonComponent.onClick.AddListener(() => OnIslandButtonClicked(worldName));
        }
        else
        {
            Debug.LogError("Button component not found on the island button prefab.");
        }
    }
    
    private void OnIslandButtonClicked(string worldName)
    {
        //TODO: Logic to quicktravel to the selected island
        return;
    }
    
    private Dictionary<string, List<string>> ExtractPlayersAndWorlds()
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

