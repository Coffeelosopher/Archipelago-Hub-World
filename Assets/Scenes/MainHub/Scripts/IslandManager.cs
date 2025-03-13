using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Random = UnityEngine.Random;

[System.Serializable]
public class ActiveUser
{
    public string username;
    public string selectedPage;
}

public class IslandManager : MonoBehaviour
{
    [Header("Configuration")] public float radius = 1000f;
    public float minHeight = 10f;
    public float maxHeight = 50f;
    public float minDistanceBetweenIslands = 50f;
    public GameObject portalPrefab;
    public GameObject textPrefab;

    private List<Vector3> islandPositions = new List<Vector3>();
    private Scene mainScene;

    private static readonly string AppDataPath =
        Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
            "Archipelago");

    private static readonly string ConfigPath = Path.Combine(AppDataPath, "settings", "config.json");

    [Header("User Island Spiral Settings")]
    public float userIslandHelixRadius = 20f;

    public float userIslandHeightIncrement = 15f;
    public float userIslandAngleIncrement = 45f;

    private int userIslandCount = 0;

    public Dictionary<string, Vector3> IslandNameDictionary = new Dictionary<string, Vector3>();

    void Start()
    {
        mainScene = SceneManager.GetActiveScene();
        islandPositions.Add(new Vector3(0, 120, 0)); // Main island position
        StartCoroutine(GenerateIslandsAsync());
    }

    IEnumerator GenerateIslandsAsync()
    {
        Debug.Log("Generating Islands...");
        List<string> islandSceneNames = GetIslandSceneNames();
        foreach (string sceneName in islandSceneNames)
        {
            yield return LoadAndCheckIsland(sceneName);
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
            if (sceneName != mainScene.name)
            {
                names.Add(sceneName);
            }
        }

        return names;
    }

    IEnumerator LoadAndCheckIsland(string sceneName)
    {
        //Debug.Log($"Loading scene {sceneName} to check for userIsland tag...");
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        yield return asyncLoad;

        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        Scene islandScene = SceneManager.GetSceneByName(sceneName);
        if (!islandScene.IsValid())
        {
            //Debug.LogError($"Failed to load scene: {sceneName}");
            yield break;
        }

        // Extract username and levelname from scene path
        string scenePath = islandScene.path;
        string[] pathParts = scenePath.Split('/');
        int userContentIndex = Array.IndexOf(pathParts, "UserContent");
        if (userContentIndex == -1 || userContentIndex + 2 >= pathParts.Length)
        {
            Debug.Log($"Scene {sceneName} is not under Usercontent directory.");
            yield return SceneManager.UnloadSceneAsync(islandScene);
            yield break;
        }

        string username = pathParts[userContentIndex + 1];
        string levelname = pathParts[userContentIndex + 2];

        // Check if any root object has the "userIsland" tag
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
            //Debug.Log($"Scene {sceneName} does not contain userIsland tag. Unloading.");
            yield return SceneManager.UnloadSceneAsync(islandScene);
            yield break;
        }

        // Find the Island parent object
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
            //Debug.Log($"Island scene {sceneName} has no root object with 'Island' tag!");
            yield return SceneManager.UnloadSceneAsync(islandScene);
            yield break;
        }

        // Move island to main scene and unload additive scene
        SceneManager.MoveGameObjectToScene(islandParent, mainScene);
        yield return SceneManager.UnloadSceneAsync(islandScene);

        // Position as user island
        Vector3 position = CalculateUserIslandPosition();
        islandParent.transform.position = position;
        islandParent.transform.rotation = Quaternion.identity;

        // Add to dictionary with composite key
        string compositeKey = $"{username}_{levelname}";
        IslandNameDictionary.Add(compositeKey, position);
        Debug.Log(compositeKey + " + " + position + "Added to dictionary");

        CreatePortalText(islandParent.transform, username, levelname);
    }



    Vector3 CalculateUserIslandPosition()
    {
        Vector3 position;
        float curentRadius = radius;
        do
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(0f, curentRadius);
            position = new Vector3(
                Mathf.Cos(angle) * distance,
                Random.Range(minHeight, maxHeight),
                Mathf.Sin(angle) * distance
            );
            if (!IsPositionValid(position))
                curentRadius += minDistanceBetweenIslands;
        } while (!IsPositionValid(position));

        userIslandCount++;
        return position;
    }

    bool IsPositionValid(Vector3 position)
    {
        foreach (Vector3 islandPos in islandPositions)
        {
            if (Vector3.Distance(islandPos, position) < minDistanceBetweenIslands)
            {
                return false;
            }
        }
        return true;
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