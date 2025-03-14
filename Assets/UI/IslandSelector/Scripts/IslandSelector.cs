using System.IO;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Scenes.MainHub.Scripts;
using Unity.VisualScripting;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class IslandSelector : MonoBehaviour
{
    private static IslandSelector Instance { get; set; }
    
    public GameObject playerButtonPrefab;
    public GameObject islandButtonPrefab;

    private static Vector3 compassTarget = new Vector3(0, 100, 0);
    
    private static readonly string AppDataPath = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "Archipelago");
    private static readonly string JsonAssetDatabasePath = Path.Combine(AppDataPath, "gitmanager", "localRepo.json");
    private static readonly string ConfigPath = Path.Combine(AppDataPath, "settings", "config.json");
    
    [SerializeField] private GameObject islandSelectorCanvas;
    [SerializeField] private GameObject scrollViewContentPlayers;
    [SerializeField] private GameObject scrollViewContentIslands;

    private GameObject playerObject;
    
    private static Dictionary<string, List<string>> _playersAndWorlds;
    private static string _activeUser;
    private static string _selectedPlayerName;
    private static string _selectedIslandName;
    private static string _selectedIslandFullName;
    private static string _outlinedIslandName;
    private static string _outlinedIslandFullName;
    private string suffix = "";
    private float distanceToIsland;
    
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

        islandSelectorCanvas.SetActive(false); // Hide menu at start

        _playersAndWorlds = ExtractPlayersAndWorlds();  // Extract players and their worlds from the JSON file
        _activeUser = ExtractCurrentUser(); // Extract the current user from the config file
        
        // Add player buttons to the scroll view
        foreach (string player in _playersAndWorlds.Keys)
        {
            AddPlayerButton(player);
        }
        
        playerObject = GameObject.Find("Player");
    }

    // Update is called once per frame
    void Update()
    {
        // Listen for M key in any scene
        if (Input.GetKeyDown(KeyCode.M) && SceneManager.GetActiveScene().name == "MainHub")
        {
            GameObject menuCanvas = GameObject.Find("MenuCanvas");
            
            if (menuCanvas != null) { return; }
            
            // Lock mouse and toggle canvas visibility
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ToggleIslandSelector();
        }

        CalculateDistanceToOutlinedIsland();
        if (distanceToIsland < 10 && _outlinedIslandFullName != "")
        {
            IslandManager.DeactivateOutlineOfIsland(_outlinedIslandFullName);
            _outlinedIslandFullName = "";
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

    private void CalculateDistanceToOutlinedIsland()
    {
        // Get the player's position
        Vector3 playerPos = playerObject.transform.position;
        
        // Get the position of the outlined island
        // TODO: use island manager dictionary to get the position of island
        Vector3 islandPos = new Vector3(500, 0, 0);
        
        // Calculate the distance between the player and the island
        distanceToIsland = Vector3.Distance(playerPos, islandPos);
    }
    
    private void AddPlayerButton(string playerName)
    {
        // Create a new player button
        GameObject playerButton = Instantiate(playerButtonPrefab, scrollViewContentPlayers.transform);
        suffix = (playerName == _activeUser) ? " (You)" : ""; // Add suffix to the player name label
        playerButton.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = playerName + suffix;
        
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
        _selectedIslandName = ""; // Reset the selected island name
        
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
    
    private void OnIslandButtonClicked(string islandName)
    {
        GameObject gameManager = GameObject.Find("GameManager");
        IslandManager islandManagerScript = gameManager.GetComponent<IslandManager>();
        
        _selectedIslandName = islandName; // Set the selected island name
        _selectedIslandFullName = _selectedPlayerName + "_" + _selectedIslandName;
    }

    public void OnCompassButtonClicked()
    {
        // TODO: Extract Island position from IslandManager dictionary
        compassTarget = new Vector3(500, 0, 0);
        
        // Outline the selected island
        if (_selectedIslandFullName != _outlinedIslandFullName)
        {
            if (_outlinedIslandFullName != "")
            {
                IslandManager.DeactivateOutlineOfIsland(_outlinedIslandFullName);
            }
            
            IslandManager.ActivateOutlineOfIsland(_selectedIslandFullName);
        }

        _outlinedIslandFullName = _selectedPlayerName + "_" + _selectedIslandName;
    }
    
    public void OnFastTravelButtonClicked()
    {
        // TODO: Get island coordinates from island manager dictionary
        Quicktravle quickTravelScript = playerObject.GetComponentInChildren<Quicktravle>();
        quickTravelScript.QuicktravleToCoordinate(500f, 0f, 0f);
    }

    public static Vector3 getCompassTarget()
    {
        return compassTarget;
    }

    private Dictionary<string, List<string>> ExtractPlayersAndWorlds()
    {
        // Initialize the dictionary to store players and their worlds
        Dictionary<string, List<string>> playersAndWorlds = new Dictionary<string, List<string>>();

        // Check if the JSON file exists
        if (!File.Exists(JsonAssetDatabasePath))
        {
            Debug.LogError($"JSON file not found at: {JsonAssetDatabasePath}");
            return playersAndWorlds; // Return an empty dictionary
        }

        try
        {
            // Read the JSON file
            string jsonContent = File.ReadAllText(JsonAssetDatabasePath);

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
    
    private string ExtractCurrentUser()
    {
        // Check if the config file exists
        if (!File.Exists(ConfigPath))
        {
            Debug.LogError($"Config file not found at: {ConfigPath}");
            return null; // Return null if the config file does not exist
        }

        try
        {
            // Read the config file
            string jsonContent = File.ReadAllText(ConfigPath);

            // Deserialize the JSON into a ConfigData object
            ActiveUser user = JsonUtility.FromJson<ActiveUser>(jsonContent);

            // Check if the deserialized data is valid
            if (user != null)
            {
                // Return the current player name
                return user.username;
            }
            
            Debug.LogError("Invalid JSON data or no current player found.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Failed to parse JSON file: {ex.Message}");
        }

        // Return null if the current player could not be extracted
        return null;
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

    [System.Serializable]
    public class ActiveUser
    {
        public string username;
        public string selectedPage;
    }
}

