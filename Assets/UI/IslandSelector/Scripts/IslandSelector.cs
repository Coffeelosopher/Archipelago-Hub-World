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
    private IslandManager islandManagerScript;
    private Vector3 playerPos;
    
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
        islandSelectorCanvas.SetActive(false); // Hide menu at start

        _playersAndWorlds = ExtractPlayersAndWorlds();  // Extract players and their worlds from the JSON file
        _activeUser = ExtractCurrentUser(); // Extract the current user from the config file
        
        playerObject = GameObject.Find("Player");
        
        GameObject gameManager = GameObject.Find("GameManager");
        islandManagerScript = gameManager.GetComponent<IslandManager>();
        
        // Add player buttons to the scroll view
        foreach (string player in _playersAndWorlds.Keys)
        {
            AddPlayerButton(player);
        }
    }

    // Update is called once per frame
    void Update()
    {
        // Listen for tab key in any scene
        if (Input.GetKeyDown(KeyCode.Tab) && SceneManager.GetActiveScene().name == "MainHub")
        {
            GameObject menuCanvas = GameObject.Find("MenuCanvas");
            
            if (menuCanvas != null) { return; }
            
            // Lock mouse and toggle canvas visibility
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ToggleIslandSelector();
        }

        distanceToIsland = CalculateDistanceToOutlinedIsland();
        if (distanceToIsland < 80f)
        {
            IslandManager.DeactivateOutlineOfIsland(_outlinedIslandFullName);
            _outlinedIslandFullName = "";
        }
    }

    private void ToggleIslandSelector()
    {
        islandSelectorCanvas.SetActive(!islandSelectorCanvas.activeSelf);
        
        Time.timeScale = islandSelectorCanvas.activeSelf ? 0f : 1f;
        
        if (!islandSelectorCanvas.activeSelf)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private float CalculateDistanceToOutlinedIsland()
    {
        // Get the player's position
        if (playerObject != null)
        {
            playerPos = playerObject.transform.position;
        }
        else
        {
            playerPos = new Vector3(0, 0, 0);
        }

        if (_outlinedIslandFullName == "") { return 0f; }
        
        foreach (string key in islandManagerScript.IslandNameDictionary.Keys)
        {
            if (key == _outlinedIslandFullName)
            {
                Vector3 islandPos = islandManagerScript.IslandNameDictionary[_outlinedIslandFullName];
                // Calculate the distance between the player and the island
                float distance = Vector3.Distance(playerPos, islandPos);

                return distance;
            }
        }
        
        Debug.Log("No key in IslandManager.IslandNameDictionary called: " + _outlinedIslandFullName);
        return 0f;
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
            if (islandManagerScript.IslandNameDictionary.ContainsKey(_selectedPlayerName + "_" + world))
            {
                AddIslandButton(world);
            }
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
        // Update islandManagerScript reference
        GameObject gameManager = GameObject.Find("GameManager");
        islandManagerScript = gameManager.GetComponent<IslandManager>();
        
        _selectedIslandName = islandName; // Set the selected island name
        _selectedIslandFullName = _selectedPlayerName + "_" + _selectedIslandName;
    }

    public void OnCompassButtonClicked()
    {
        GameObject gameManager = GameObject.Find("GameManager");
        islandManagerScript = gameManager.GetComponent<IslandManager>();

        // Check if the selected island is in the IslandNameDictionary
        foreach (string key in islandManagerScript.IslandNameDictionary.Keys)
        {
            if (key == _selectedIslandFullName)
            {
                // Set the compass target to the selected island
                compassTarget = islandManagerScript.IslandNameDictionary[_selectedIslandFullName];
                Debug.Log("Compass Target: " + compassTarget);
            }
        }
        
        // Outline the selected island if it is not already outlined
        if (_selectedIslandFullName != _outlinedIslandFullName)
        {
            // Deactivate the outline of the previously selected island
            IslandManager.DeactivateOutlineOfIsland(_outlinedIslandFullName);
            // Activate the outline of the selected island
            IslandManager.ActivateOutlineOfIsland(_selectedIslandFullName);
        }
        
        _outlinedIslandFullName = _selectedIslandFullName;
    }
    
    public void OnFastTravelButtonClicked()
    {
        // Get IslandManager script
        GameObject gameManager = GameObject.Find("GameManager");
        islandManagerScript = gameManager.GetComponent<IslandManager>();
        
        // Get the target position of the selected island and quick travel to it
        Vector3 travelTarget = islandManagerScript.IslandNameDictionary[_selectedIslandFullName];
        Quicktravel quickTravelScript = playerObject.GetComponentInChildren<Quicktravel>();
        quickTravelScript.QuicktravleToCoordinate(travelTarget.x, travelTarget.y, travelTarget.z);

        ToggleIslandSelector();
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

