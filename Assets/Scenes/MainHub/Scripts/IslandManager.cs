using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;
using TMPro;
using Random = UnityEngine.Random;

public class IslandManager : MonoBehaviour
{
    [Header("Configuration")]
    public float radius = 1000f;
    public float minHeight = 10f;
    public float maxHeight = 50f;
    public float minDistanceBetweenIslands = 100f;
    public GameObject portalPrefab;
    public GameObject textPrefab;
    
    private List<Vector3> islandPositions = new List<Vector3>();
    private Scene mainScene;

    private static readonly string AppDataPath =
        Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
            "Archipelago");

    private static readonly string ConfigPath = Path.Combine(AppDataPath, "settings", "config.json");


    [Header("Active User Spiral Settings")]
    // These parameters control the spiral (helix) for the active user's islands.
    public float userIslandHelixRadius = 100f;
    public float userIslandHeightIncrement = 0f;
    public float userIslandAngleIncrement = 45f; // in degrees
    // Counter for the active user's islands (used in the spiral calculation).
    private int activeUserIslandCount = 0;
    
    private float activeUserAdditionalYOffset = 300f;

    [Header("Other Player Circle Settings")]
    // For non-active players, their island circles are placed far from the spawn.
    public float otherPlayerCircleSpacing = 1000f;
    // The radius of each player’s island circle (the area in which that player's islands will be placed).
    public float playerCircleRadius = 400f;
    // Angle increment to arrange circles around the spawn.
    public float circleAngleIncrement = 45f;
    // Counter for non-active players.
    private int otherPlayerCount = 0;

    // Maps each username to a circle center position.
    private Dictionary<string, Vector3> playerCircleCenters = new Dictionary<string, Vector3>();
    // Tracks island positions per player to ensure islands don’t overlap within a given circle.
    private Dictionary<string, List<Vector3>> playerIslandPositions = new Dictionary<string, List<Vector3>>();

    // Dictionary to keep track of island positions with a composite key.
    public Dictionary<string, Vector3> IslandNameDictionary = new Dictionary<string, Vector3>();
    
    void Start()
    {
        mainScene = SceneManager.GetActiveScene();
        // The spawn (or main island) position.
        islandPositions.Add(new Vector3(0, 120, 0));
        StartCoroutine(GenerateIslandsAsync());
    }

    IEnumerator GenerateIslandsAsync()
    {
        List<string> islandSceneNames = GetIslandSceneNames();

        foreach (string sceneName in islandSceneNames)
        {
            Debug.Log(sceneName);
            yield return LoadAndPositionIsland(sceneName);
        }
        Debug.Log("Finished generating islands.");

    }

    List<string> GetIslandSceneNames()
    {
        List<string> names = new List<string>();
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            string sceneName = Path.GetFileNameWithoutExtension(scenePath);
            if (sceneName != mainScene.name && sceneName != "Menu" && sceneName.Contains("Island"))
            {
                names.Add(sceneName);
            }
        }
        return names;
    }

  IEnumerator LoadAndPositionIsland(string sceneName)
    {
        // Load the island scene additively.
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        yield return asyncLoad;
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        Scene islandScene = SceneManager.GetSceneByName(sceneName);
        if (!islandScene.IsValid())
        {
            yield break;
        }

        // Extract username and levelname from the scene path.
        string scenePath = islandScene.path;
        string[] pathParts = scenePath.Split('/');
        int userContentIndex = Array.IndexOf(pathParts, "UserContent");
        if (userContentIndex == -1 || userContentIndex + 2 >= pathParts.Length)
        {
            Debug.Log($"Scene {sceneName} is not under UserContent directory.");
            yield return SceneManager.UnloadSceneAsync(islandScene);
            yield break;
        }

        string username = pathParts[userContentIndex + 1];
        string levelname = pathParts[userContentIndex + 2];
        
        Debug.Log($"Scene {sceneName} is under UserContent directory.");

        // Check for the presence of a "userIsland" tag.
        bool hasUserIsland = false;
        GameObject[] roots = islandScene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            if (root != null && root.CompareTag("userIsland"))
            {
                hasUserIsland = true;
                break;
            }
        }
        if (!hasUserIsland)
        {
            yield return SceneManager.UnloadSceneAsync(islandScene);
            yield break;
        }

        // Find the island parent object (tagged "userIsland").
        GameObject islandParent = null;
        foreach (GameObject root in roots)
        {
            if (root.CompareTag("userIsland"))
            {
                islandParent = root;
                break;
            }
        }
        if (islandParent == null)
        {
            yield return SceneManager.UnloadSceneAsync(islandScene);
            yield break;
        }

        // Move island to the main scene and unload the additive scene.
        SceneManager.MoveGameObjectToScene(islandParent, mainScene);
        
        AddOutlineToIsland(islandParent);
        
        yield return SceneManager.UnloadSceneAsync(islandScene);

        // Get the active user from the function.
        string activeUser = GetActiveUser();

        // Set up the player's circle center if it doesn't already exist.
        if (!playerCircleCenters.ContainsKey(username))
        {
            Vector3 center;
            if (username == activeUser)
            {
                // For the active user, the circle center is the spawn (optionally with a small offset).
                center = islandPositions[0];
            }
            else
            {
                // For non-active users, determine a circle center that does not overlap with existing ones.
                float angle = otherPlayerCount * circleAngleIncrement * Mathf.Deg2Rad;
                float spacing = otherPlayerCircleSpacing;
                Vector3 candidateCenter;
                bool collides;
                do
                {
                    candidateCenter = new Vector3(
                        Mathf.Cos(angle) * spacing,
                        islandPositions[0].y,
                        Mathf.Sin(angle) * spacing
                    );
                    collides = false;
                    foreach (var existingCenter in playerCircleCenters.Values)
                    {
                        // Ensure a minimum separation (twice the circle radius).
                        if (Vector3.Distance(candidateCenter, existingCenter) < playerCircleRadius * 2)
                        {
                            collides = true;
                            break;
                        }
                    }

                    if (collides)
                    {
                        spacing += playerCircleRadius; // Increase spacing if candidate collides.
                    }
                } while (collides);

                center = candidateCenter;
                otherPlayerCount++;

                // Create a visual circle to show the area.
                CreateCircleVisualization(center, playerCircleRadius, username);
            }

            playerCircleCenters.Add(username, center);
            playerIslandPositions.Add(username, new List<Vector3>());
        }
        Vector3 playerCenter = playerCircleCenters[username];

        // Calculate the island's position.
        Vector3 position = CalculatePlayerIslandPosition(username, playerCenter);
        islandParent.transform.position = position;
        islandParent.transform.rotation = Quaternion.identity;

        // Save the island position using a composite key.
        string compositeKey = $"{username}_{levelname}";
        IslandNameDictionary.Add(compositeKey, position);
        Debug.Log(compositeKey + " added at " + position);
        
        // Rename the island object.
        islandParent.name = $"{username}_{levelname}";

        CreatePortalText(islandParent.transform, username, levelname);
    }

    private void AddOutlineToIsland(GameObject island)
    {
        // get outline of gameobject
        Outline outline = island.AddComponent<Outline>();
        
        // configure Island Outline 
        outline.OutlineMode = Outline.Mode.OutlineVisible;
        outline.OutlineColor = Color.white;
        outline.OutlineWidth = 8f;
        
        // deactivate Outline 
        outline.enabled = false;
    }
    
    // Returns the active user's username.
    private string GetActiveUser()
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

    // Calculates the island position.
    // For the active user, islands are arranged in a spiral (helix) above the spawn.
    // For other users, islands are placed randomly within their circle.
    Vector3 CalculatePlayerIslandPosition(string username, Vector3 circleCenter)
    {
        if (username == GetActiveUser())
        {
            // Calculate spiral offset.
            float angle = activeUserIslandCount * userIslandAngleIncrement * Mathf.Deg2Rad * 5;
            float xOffset = Mathf.Cos(angle) * userIslandHelixRadius;
            float zOffset = Mathf.Sin(angle) * userIslandHelixRadius;
            float yOffset = activeUserIslandCount * userIslandHeightIncrement * 15;
            activeUserIslandCount++;
            return islandPositions[0] + new Vector3(xOffset, yOffset + activeUserAdditionalYOffset, zOffset);
        }
        else
        {
            Vector3 position;
            int attempts = 0;
            List<Vector3> existingPositions = playerIslandPositions[username];
            do
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(0f, playerCircleRadius);
                // Optionally, add a small vertical variation.
                float y = circleCenter.y + Random.Range(-5f, 5f);
                position = new Vector3(
                    circleCenter.x + Mathf.Cos(angle) * distance,
                    y,
                    circleCenter.z + Mathf.Sin(angle) * distance
                );
                attempts++;
                if (attempts > 100)
                    break;
            } while (!IsPositionValidForPlayer(position, existingPositions));
            existingPositions.Add(position);
            return position;
        }
    }

    public static async Task DeactivateOutlineOfIsland(string islandName)
    {
      // avoid blocking  
      await Task.Yield(); 
      
      // get island via name and disable outline script 
      GameObject island = GameObject.Find(islandName);
      Outline outline = island.GetComponent<Outline>();  
      outline.enabled = false;
    }

    public static async Task ActivateOutlineOfIsland(string islandName)
    {
      // avoid blocking  
      await Task.Yield(); 
      
      // get island via name and enable outline script
      GameObject island = GameObject.Find(islandName);
      Outline outline = island.GetComponent<Outline>();  
      outline.enabled = true;
    }
    
    Vector3 CalculateIslandPosition()
    {
        Vector3 position;
        float currentRadius = radius;

        do
        {
            float angle = Random.Range(0f, Mathf.PI * 2);
            float distance = Random.Range(0f, currentRadius);
            position = new Vector3(
                Mathf.Cos(angle) * distance,
                Random.Range(minHeight, maxHeight),
                Mathf.Sin(angle) * distance
            );
            currentRadius += !IsPositionValid(position) ? minDistanceBetweenIslands : 0;
        } while (!IsPositionValid(position));

        islandPositions.Add(position);
        return position;
    }

    bool IsPositionValid(Vector3 position)
    {
        foreach (Vector3 existingPos in islandPositions)
        {
            if (Vector3.Distance(position, existingPos) < minDistanceBetweenIslands)
                return false;
        }
        return true;
    }



   // Ensure the new position is far enough from existing islands in the same player's circle.
    bool IsPositionValidForPlayer(Vector3 position, List<Vector3> existingPositions)
    {
        foreach (Vector3 pos in existingPositions)
        {
            if (Vector3.Distance(pos, position) < minDistanceBetweenIslands)
            {
                return false;
            }
        }
        return true;
    }

    // Creates a circle visualization using a LineRenderer.
    private void CreateCircleVisualization(Vector3 center, float radius, string username)
    {
        int segments = 64;
        GameObject circleObj = new GameObject("PlayerCircle");
        circleObj.transform.position = center;

        LineRenderer lineRenderer = circleObj.AddComponent<LineRenderer>();
        lineRenderer.positionCount = segments + 1;
        lineRenderer.loop = true;
        lineRenderer.widthMultiplier = 2f;
        // Optionally set a material and color.
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.startColor = Color.cyan;
        lineRenderer.endColor = Color.cyan;

        Vector3[] points = new Vector3[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float angle = (float)i / segments * 2 * Mathf.PI;
            points[i] = center + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
        }
        lineRenderer.SetPositions(points);
        
        // Create a text label above the circle for the player name.
        GameObject circleText = GameObject.Instantiate(textPrefab, circleObj.transform);
        TextMeshPro textMesh = circleText.GetComponent<TextMeshPro>();
        if (textMesh != null)
        {
            textMesh.text = $"{username}";
        }
        else
        {
            Debug.LogError("Text prefab missing TextMeshPro component!");
        }
        // scale the circle text game object up
        circleText.transform.localScale = new Vector3(10, 10, 10);
        circleText.transform.position = center + Vector3.up * 50;
        circleText.AddComponent<FacePlayer>();
    }

    void CreatePortalText(Transform parent, string username, string levelname)
    {
        if (!textPrefab) return;

        GameObject textObj = Instantiate(textPrefab, parent.position + Vector3.up * 40, Quaternion.identity);
        textObj.name = $"{username}_{levelname}_Text";

        TextMeshPro textMesh = textObj.GetComponent<TextMeshPro>();
        if (textMesh != null)
        {
            textMesh.text = $"{username}\n{levelname}";
        }
        else
        {
            Debug.LogError("Text prefab missing TextMeshPro component!");
        }
        
        textObj.AddComponent<FacePlayer>();
    }
}

[System.Serializable]
public class ActiveUser
{
    public string username;
    public string selectedPage;
}