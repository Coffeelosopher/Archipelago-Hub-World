using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;
using TMPro;

public class IslandManager : MonoBehaviour
{
    [Header("Configuration")]
    public float radius = 1000f;
    public float minHeight = 10f;
    public float maxHeight = 50f;
    public float minDistanceBetweenIslands = 50f;
    public GameObject portalPrefab;
    public GameObject textPrefab;
    public string islandsFolderPath = "Assets/IslandEditor/Islands";

    private List<Vector3> islandPositions = new List<Vector3>();
    private Scene mainScene;

    void Start()
    {
        mainScene = SceneManager.GetActiveScene();
        islandPositions.Add(new Vector3(0, 120, 0)); // Player start position
        StartCoroutine(GenerateIslandsAsync());
        Debug.Log("Found " + GetIslandSceneNames().Count + " islands.");
    }

    IEnumerator GenerateIslandsAsync()
    {
        List<string> islandSceneNames = GetIslandSceneNames();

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
            if (scenePath.StartsWith(islandsFolderPath))
            {
                string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
                if (sceneName != mainScene.name) names.Add(sceneName);
            }
        }
        return names;
    }

    IEnumerator LoadAndPositionIsland(string sceneName)
    {
        Debug.Log("Loading " + sceneName + "...");
        // Load island scene additively
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        yield return asyncLoad;

        Scene islandScene = SceneManager.GetSceneByName(sceneName);
        GameObject[] roots = islandScene.GetRootGameObjects();

        if (roots.Length == 0)
        {
            Debug.LogError($"Island scene {sceneName} has no root objects!");
            SceneManager.UnloadSceneAsync(islandScene);
            yield break;
        }
        
        bool hasPortal = false;
        foreach (GameObject root in roots)
        {
            if (root.CompareTag("Portal") || root.GetComponentsInChildren<Transform>().Any(t => t.CompareTag("Portal")))
            {
                hasPortal = true;
                break;
            }
        }

        if (!hasPortal)
        {
            Debug.LogWarning($"Island scene {sceneName} does not contain a Portal object!");
            SceneManager.UnloadSceneAsync(islandScene);
            yield break;
        }

        // Move island to main scene
        GameObject island = roots[0];
        AddOutlineToIsland(island);
        
        SceneManager.MoveGameObjectToScene(island, mainScene);
        yield return SceneManager.UnloadSceneAsync(islandScene);

        // Position island
        Vector3 position = CalculateIslandPosition();
        island.transform.position = position;
        island.transform.rotation = Quaternion.identity;

        // Create portal
        //CreatePortal(position, sceneName);
    }

    private void AddOutlineToIsland(GameObject island)
    {
        // get outline of gameobject
        Outline outline = island.AddComponent<Outline>();
        
        // configure Island Outline 
        outline.OutlineMode = Outline.Mode.OutlineAll;
        outline.OutlineColor = Color.white;
        outline.OutlineWidth = 8f;
        
        // deactivate Outline 
        outline.enabled = false;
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

        GameObject textObj = Instantiate(textPrefab, parent.position + Vector3.up * 20, Quaternion.identity);
        textObj.name = $"{sceneName}_Text";

        if (textObj.TryGetComponent(out TMPro.TextMeshPro textMesh))
            textMesh.text = sceneName;
        else
            Debug.LogError("Text prefab missing TextMeshPro component!");

        textObj.AddComponent<FacePlayer>();
    }
}