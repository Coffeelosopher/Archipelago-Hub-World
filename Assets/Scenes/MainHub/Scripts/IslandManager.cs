using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages the generation and placement of islands and portals in a circular pattern.
/// </summary>
public class IslandManager : MonoBehaviour
{
    /// <summary>
    /// Prefab for the island.
    /// </summary>
    public GameObject islandPrefab;
    
    public float radius = 1000f;
    public float minHeight = 10f;
    public float maxHeight = 50f;
    public float minDistanceBetweenIslands = 50f;

    /// <summary>
    /// Prefab for the portal.
    /// </summary>
    public GameObject portalPrefab;

    /// <summary>
    /// Prefab for the text above the portal.
    /// </summary>
    public GameObject textPrefab;

    /// <summary>
    /// List of positions where islands are placed.
    /// </summary>
    public List<Vector3> islandPositions = new List<Vector3>();

    /// <summary>
    /// List of islands that have been generated.
    /// </summary>
    public List<GameObject> islands = new List<GameObject>();
    
    /// <summary>
    /// Flag to check if the islands have been generated.
    /// </summary>
    public bool finishedGenerating = false;

    /// <summary>
    /// Initializes the island manager and generates islands in a circle.
    /// </summary>
    void Start()
    {
        GenerateIslandsInCircle();
        islandPositions.Add(new Vector3(0, 120, 0)); // Start position of the player
    }

    /// <summary>
    /// Generates islands in a circular pattern and places portals on them.
    /// </summary>
    void GenerateIslandsInCircle()
    {
        List<string> scenes = new List<string>();
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            
            if(!scenePath.Contains("Assets/Scenes"))
            {
                continue;
            }
            
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);

            if (!string.IsNullOrEmpty(sceneName) && sceneName != SceneManager.GetActiveScene().name)
            {
                scenes.Add(sceneName);
            }
        }

        string currentScene = SceneManager.GetSceneByName(Global.Manager.mainHubName).name;
        scenes.Remove(currentScene);
        
        for (int i = 0; i < scenes.Count; i++)
        {
            Vector3 position;
            bool positionValid;
            float currentRadius = radius;

            do
            {
                // Random angle and distance for each island
                float angle = Random.Range(0f, Mathf.PI * 2);
                float distance = Random.Range(0f, currentRadius);
                float xPos = Mathf.Cos(angle) * distance;
                float zPos = Mathf.Sin(angle) * distance;
                float yPos = Random.Range(minHeight, maxHeight);
                position = new Vector3(xPos, yPos, zPos);

                // Check if the position is far enough from all other islands
                positionValid = true;
                foreach (var existingPosition in islandPositions)
                {
                    if (Vector3.Distance(position, existingPosition) < minDistanceBetweenIslands)
                    {
                        positionValid = false;
                        break;
                    }
                }

                // Increase the radius if no valid position is found
                if (!positionValid)
                {
                    currentRadius += minDistanceBetweenIslands;
                }
            } while (!positionValid);

            // Store the valid position
            islandPositions.Add(position);

            // Instantiate the island
            GameObject island = Instantiate(islandPrefab, position, Quaternion.identity);
            
            // Add island to island list
            islands.Add(island);
            
            // Instantiate the portal
            GameObject portal = Instantiate(portalPrefab, position + Vector3.up * 30, Quaternion.identity);
            
            // Scale the portal by 30
            portal.transform.localScale = new Vector3(30, 30, 30);
            
            Debug.Log("Created portal for scene: " + scenes[i]);
            PortalController portalController = portal.GetComponent<PortalController>();
            if (portalController != null)
            {
                portalController.targetScene = scenes[i];
            }
            else
            {
                Debug.LogError("Portal prefab does not have a PortalController component!");
            }

            CreateTextAbovePortal(portal, scenes[i]);

            FloatingIslandGen generator = island.GetComponent<FloatingIslandGen>();
            if (generator != null)
            {
                generator.grassSegments = Random.Range(30, 40);
                generator.grassRadius = Random.Range(50f, 60f);
                generator.islandDepth = Random.Range(40f, 80f);
                generator.numBottomRings = Random.Range(6, 10);
                generator.noiseFrequency = Random.Range(2f, 50f);
                generator.noiseAmplitude = Random.Range(2f, 50f);
                generator.verticalNoiseAmplitude = Random.Range(1f, 10f);
                generator.GenerateIsland();
            }
        }
        Debug.Log("Set finishedGenerating to true");
        finishedGenerating = true;
    }
    
    /// <summary>
    /// Creates a text object above the portal displaying the scene name.
    /// </summary>
    /// <param name="portal">The portal GameObject.</param>
    /// <param name="sceneName">The name of the scene to display.</param>
    private void CreateTextAbovePortal(GameObject portal, string sceneName)
    {
        if (textPrefab == null)
        {
            Debug.LogError("Text prefab is not assigned in the PortalManager!");
            return;
        }
        
        GameObject textObject = Instantiate(textPrefab, portal.transform.position + Vector3.up * 20, Quaternion.identity);
        textObject.name = sceneName + "_Text";

        TMPro.TextMeshPro textMesh = textObject.GetComponent<TMPro.TextMeshPro>();
        if (textMesh != null)
        {
            textMesh.text = sceneName;
        }
        else
        {
            Debug.LogError("Text prefab does not have a TextMeshPro component!");
        }

        textObject.AddComponent<FacePlayer>();
    }
}