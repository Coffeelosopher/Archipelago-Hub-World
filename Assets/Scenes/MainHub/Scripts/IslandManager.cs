using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

[System.Serializable]
public class ActiveUser
{
    public string username;
    public string selectedPage;
}

public class IslandManager : MonoBehaviour
{
    [Header("Configuration")]
    public float radius = 1000f;
    public float minHeight = 10f;
    public float maxHeight = 50f;
    public float minDistanceBetweenIslands = 50f;
    public GameObject portalPrefab;
    public GameObject textPrefab;
    
#if UNITY_EDITOR
    // Editor-only folder path used for filtering island scenes.
    public string islandsFolderPath = "Assets/IslandEditor/Islands";
    private string userFolderPath;
#endif

    private List<Vector3> islandPositions = new List<Vector3>();
    private Scene mainScene;

    private static readonly string AppDataPath = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "Archipelago");
    private static readonly string ConfigPath = Path.Combine(AppDataPath, "settings", "config.json");

    void Start()
    {
        mainScene = SceneManager.GetActiveScene();
        
#if UNITY_EDITOR
        userFolderPath = Path.Combine("Assets", "Usercontent", ExtractCurrentUser());
        Debug.Log("Found user: " + userFolderPath);
#else
        Debug.Log("Running in build mode – skipping user folder logic.");
#endif

        // Add the player start position (so islands don't spawn too close)
        islandPositions.Add(new Vector3(0, 120, 0)); 
        StartCoroutine(GenerateIslandsAsync());
        
        Debug.Log("Found " + GetIslandSceneNames().Count + " islands.");
    }

#if UNITY_EDITOR
    private string ExtractCurrentUser()
    {
        if (!File.Exists(ConfigPath))
        {
            Debug.LogError($"Config file not found at: {ConfigPath}");
            return null;
        }

        try
        {
            string jsonContent = File.ReadAllText(ConfigPath);
            ActiveUser user = JsonUtility.FromJson<ActiveUser>(jsonContent);

            if (user != null)
                return user.username;

            Debug.LogError("Invalid JSON data or no current player found.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Failed to parse JSON file: {ex.Message}");
        }
        return null;
    }
#endif

    IEnumerator GenerateIslandsAsync()
    {
        Debug.Log("Generating Islands...");
        List<string> islandSceneNames = GetIslandSceneNames();

        foreach (string sceneName in islandSceneNames)
        {
            Debug.Log("Island scene found: " + sceneName);
        }

#if UNITY_EDITOR
        // In the Editor, add extra islands from the user folder if available.
        try
        {
            string[] userIslandFolders = Directory.GetDirectories(userFolderPath);
            foreach (var folder in userIslandFolders)
            {
                Debug.Log("User island folder: " + folder);
                string islandName = Path.GetFileName(folder);
                if (!islandSceneNames.Contains(islandName))
                {
                    islandSceneNames.Add(islandName);
                }
            }
        }
        catch (DirectoryNotFoundException)
        {
            Debug.LogWarning("User folder not found.");
        }
#endif

        Debug.Log("Locating islands...");
        foreach (string sceneName in islandSceneNames)
        {
            yield return LoadAndPositionIsland(sceneName);
        }
    }

    List<string> GetIslandSceneNames()
    {
        List<string> names = new List<string>();
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            string sceneName = Path.GetFileNameWithoutExtension(scenePath);

#if UNITY_EDITOR
            // In the Editor, only include scenes whose path starts with the specified islands folder.
            if (scenePath.StartsWith(islandsFolderPath) && sceneName != mainScene.name)
            {
                names.Add(sceneName);
            }
#else
            // In a built executable, assume every scene (except the main scene) is an island.
            if (sceneName != mainScene.name)
            {
                names.Add(sceneName);
            }
#endif
        }
        return names;
    }

    IEnumerator LoadAndPositionIsland(string sceneName)
    {
        Debug.Log("Loading " + sceneName + "...");

        // Load the island scene additively
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        yield return asyncLoad;

        // Ensure the scene is fully loaded
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        // Get the loaded scene
        Scene islandScene = SceneManager.GetSceneByName(sceneName);
        if (!islandScene.IsValid())
        {
            Debug.LogError($"Failed to load scene: {sceneName}");
            yield break;
        }

        // Get all root objects in the scene
        GameObject[] roots = islandScene.GetRootGameObjects();
        if (roots.Length == 0)
        {
            Debug.LogError($"Island scene {sceneName} has no root objects!");
            SceneManager.UnloadSceneAsync(islandScene);
            yield break;
        }

        // Find the parent GameObject with the "Island" tag
        GameObject islandParent = null;
        foreach (GameObject root in roots)
        {
            if (root.CompareTag("Island"))
            {
                islandParent = root;
                break;
            }
        }

        if (islandParent == null)
        {
            Debug.LogError($"Island scene {sceneName} does not contain a parent object with the 'Island' tag!");
            SceneManager.UnloadSceneAsync(islandScene);
            yield break;
        }

        // Move the island parent to the main scene
        SceneManager.MoveGameObjectToScene(islandParent, mainScene);

        // Unload the island scene
        yield return SceneManager.UnloadSceneAsync(islandScene);

        // Position the island
        Vector3 position = CalculateIslandPosition();
        islandParent.transform.position = position;
        islandParent.transform.rotation = Quaternion.identity;

        // Create the portal text 20 units above the island
        CreatePortalText(islandParent.transform, sceneName);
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
            if (!IsPositionValid(position))
                currentRadius += minDistanceBetweenIslands;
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

    void CreatePortal(Vector3 position, string sceneName)
    {
        Vector3 portalPos = position + Vector3.up * 30;
        GameObject portal = Instantiate(portalPrefab, portalPos, Quaternion.identity);
        portal.transform.localScale = Vector3.one * 30;

        if (portal.TryGetComponent(out PortalController portalController))
            portalController.targetScene = sceneName;
        else
            Debug.LogError("Portal prefab missing PortalController component!");

        CreatePortalText(portal.transform, sceneName);
    }

    void CreatePortalText(Transform parent, string sceneName)
    {
        if (!textPrefab) return;

        GameObject textObj = Instantiate(textPrefab, parent.position + Vector3.up * 40, Quaternion.identity);
        textObj.name = $"{sceneName}_Text";

        if (textObj.TryGetComponent(out TextMeshPro textMesh))
            textMesh.text = sceneName;
        else
            Debug.LogError("Text prefab missing TextMeshPro component!");

        textObj.AddComponent<FacePlayer>();
    }
}
