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
    public float userIslandHelixRadius = 100f;
    public float userIslandHeightIncrement = 0f;
    public float userIslandAngleIncrement = 45f; // in degrees
    private int activeUserIslandCount = 0;
    private float activeUserAdditionalYOffset = 300f;

    [Header("Other Player Sphere Settings")]
    public float otherPlayerCircleSpacing = 1000f;
    public float playerCircleRadius = 400f;
    public float playerIslandHeightVariation = 30f;
    public float circleAngleIncrement = 45f;
    private int otherPlayerCount = 0;

    private Dictionary<string, Vector3> playerCircleCenters = new Dictionary<string, Vector3>();
    private Dictionary<string, List<Vector3>> playerIslandPositions = new Dictionary<string, List<Vector3>>();
    public Dictionary<string, Vector3> IslandNameDictionary = new Dictionary<string, Vector3>();

    [Header("Bird Flock & Ring Settings")]
    // Bird flock settings
    public GameObject birdPrefab;
    public int birdsPerFlock = 5;
    public float flockSpeed = 20f; // How fast the flock container moves along the ring.
    public float flockFormationRadius = 20f; // Radius of the tight flock formation.
    // Gyroscope rotation for the rings.
    public Vector3 ringRotationSpeed = new Vector3(10f, 20f, 5f); // degrees per second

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

        SceneManager.MoveGameObjectToScene(islandParent, mainScene);
        AddOutlineToIsland(islandParent);
        yield return SceneManager.UnloadSceneAsync(islandScene);

        string activeUser = GetActiveUser();

        if (!playerCircleCenters.ContainsKey(username))
        {
            Vector3 center;
            if (username == activeUser)
            {
                center = islandPositions[0];
            }
            else
            {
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
                        if (Vector3.Distance(candidateCenter, existingCenter) < playerCircleRadius * 2)
                        {
                            collides = true;
                            break;
                        }
                    }
                    if (collides)
                    {
                        spacing += playerCircleRadius;
                    }
                } while (collides);

                center = candidateCenter;
                otherPlayerCount++;

                // Create sphere visualization with rotating rings and a circular flock of birds.
                CreateSphereVisualization(center, playerCircleRadius, username);
            }

            playerCircleCenters.Add(username, center);
            playerIslandPositions.Add(username, new List<Vector3>());
        }
        Vector3 playerCenter = playerCircleCenters[username];
        Vector3 position = CalculatePlayerIslandPosition(username, playerCenter);
        islandParent.transform.position = position;
        islandParent.transform.rotation = Quaternion.identity;

        string compositeKey = $"{username}_{levelname}";
        IslandNameDictionary.Add(compositeKey, position);
        Debug.Log(compositeKey + " added at " + position);
        
        islandParent.name = $"{username}_{levelname}";
        CreatePortalText(islandParent.transform, username, levelname);
    }

    private void AddOutlineToIsland(GameObject island)
    {
        Outline outline = island.AddComponent<Outline>();
        outline.OutlineMode = Outline.Mode.OutlineVisible;
        outline.OutlineColor = Color.white;
        outline.OutlineWidth = 8f;
        outline.enabled = false;
    }
    
    private string GetActiveUser()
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
            {
                return user.username;
            }
            Debug.LogError("Invalid JSON data or no current player found.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Failed to parse JSON file: {ex.Message}");
        }
        return null;
    }

    Vector3 CalculatePlayerIslandPosition(string username, Vector3 center)
    {
        if (username == GetActiveUser())
        {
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
                Vector3 randomOffset = Random.insideUnitSphere * playerCircleRadius;
                position = center + randomOffset;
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
        await Task.Yield(); 
        GameObject island = GameObject.Find(islandName);
        Outline outline = island.GetComponent<Outline>();  
        outline.enabled = false;
    }

    public static async Task ActivateOutlineOfIsland(string islandName)
    {
        await Task.Yield(); 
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

    // Creates a sphere visualization using three rotating rings (gyroscope effect)
    // and spawns a circular flock of birds along each ring.
    private void CreateSphereVisualization(Vector3 center, float radius, string username)
    {
        int segments = 64;
        GameObject sphereObj = new GameObject("PlayerSphere");
        sphereObj.transform.position = center;

        Color ringColor = Color.magenta;

        // Create three rings (circles) with a 45° rotation offset.
        CreateRingWithFlock(sphereObj.transform, center, radius, segments, ringColor, Vector3.forward);
        CreateRingWithFlock(sphereObj.transform, center, radius, segments, ringColor, Vector3.up);
        CreateRingWithFlock(sphereObj.transform, center, radius, segments, ringColor, Vector3.right);

        GameObject sphereText = Instantiate(textPrefab, sphereObj.transform);
        TextMeshPro textMesh = sphereText.GetComponent<TextMeshPro>();
        if (textMesh != null)
        {
            textMesh.text = $"{username}";
        }
        else
        {
            Debug.LogError("Text prefab missing TextMeshPro component!");
        }
        sphereText.transform.localScale = new Vector3(10, 10, 10);
        sphereText.transform.position = center + Vector3.up * 50;
        sphereText.AddComponent<FacePlayer>();
    }

    // Helper method to create a ring with gyroscope rotation and a flock of birds that moves along it.
   // In CreateRingWithFlock, set useWorldSpace to false for the LineRenderer,
// and spawn birds in a cluster using Random.insideUnitSphere.
    private void CreateRingWithFlock(Transform parent, Vector3 center, float radius, int segments, Color color,
        Vector3 normal)
    {
        // Create a container for the ring.
        GameObject ringContainer = new GameObject("RingContainer");
        ringContainer.transform.parent = parent;
        ringContainer.transform.position = center;

        // Add the gyroscope component to rotate the ring.
        GyroscopeRotation gyro = ringContainer.AddComponent<GyroscopeRotation>();
        gyro.rotationSpeed = ringRotationSpeed;

        // Create the ring as a child of the container.
        // GameObject ringObj = new GameObject("Ring");
        // ringObj.transform.parent = ringContainer.transform;
        // LineRenderer lineRenderer = ringObj.AddComponent<LineRenderer>();
        // lineRenderer.positionCount = segments + 1;
        // lineRenderer.loop = true;
        // lineRenderer.widthMultiplier = 2f;
        // lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        // lineRenderer.startColor = color;
        // lineRenderer.endColor = color;
        // // Set the LineRenderer to use local space so it rotates with its parent.
        // lineRenderer.useWorldSpace = false;

        // Base rotation from the provided normal, then add a 45° offset.
         Quaternion rotation = Quaternion.LookRotation(normal);
         Quaternion ringRotation = Quaternion.Euler(0, 45f, 0) * rotation;
        //
        // Vector3[] points = new Vector3[segments + 1];
        // for (int i = 0; i <= segments; i++)
        // {
        //     float angle = (float)i / segments * 2 * Mathf.PI;
        //     Vector3 point = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0);
        //     // Since we're in local space, apply the ring rotation directly.
        //     points[i] = ringRotation * point;
        // }

        // lineRenderer.SetPositions(points);

        // Create a flock container that will move along the ring.
        GameObject flockContainer = new GameObject("FlockContainer");
        flockContainer.transform.parent = ringContainer.transform;
        FlockMover flockMover = flockContainer.AddComponent<FlockMover>();
        flockMover.circleCenter = center;
        flockMover.circleRadius = radius;
        flockMover.speed = flockSpeed;
        flockMover.circleRotation = ringRotation;

        // Spawn birds in a cluster formation within a small sphere.
        for (int i = 0; i < birdsPerFlock; i++)
        {
            Vector3 localPos = Random.insideUnitSphere * flockFormationRadius;
            // Use local position for the bird relative to the flock container.
            GameObject bird = Instantiate(birdPrefab, flockContainer.transform.position + localPos, Quaternion.identity,
                flockContainer.transform);
            // Optionally, you might want to randomize the bird's rotation.
            bird.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        }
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

// Rotates its GameObject continuously based on the provided speed.
public class GyroscopeRotation : MonoBehaviour
{
    public Vector3 rotationSpeed = Vector3.zero;
    void Update()
    {
        transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);
    }
}

// Moves the flock container along a circular path (the ring).
public class FlockMover : MonoBehaviour
{
    public Vector3 circleCenter;
    public float circleRadius;
    public float speed = 20f; // degrees per second
    public float angle = 0f;  // current angle in radians
    public Quaternion circleRotation = Quaternion.identity;
    void Update()
    {
        angle += speed * Mathf.Deg2Rad * Time.deltaTime;
        Vector3 offset = new Vector3(Mathf.Cos(angle) * circleRadius, Mathf.Sin(angle) * circleRadius, 0);
        offset = circleRotation * offset;
        transform.position = circleCenter + offset;
    }
}
