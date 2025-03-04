using System.Collections;
using UnityEngine;

public class MapGenIslandNodes : MonoBehaviour
{
    /// <summary>
    /// Prefab for the island button.
    /// </summary>
    public GameObject islandButtonPrefab;

    /// <summary>
    /// The parent panel for the island buttons.
    /// </summary>
    public Transform parentPanel;
    
    
    /// <summary>
    /// Island count for naming the island node objects in the hierarchy.
    /// </summary>
    private int islandCount = 0;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StartCoroutine(WaitForIslandGeneration());
    }

    /// <summary>
    /// Initializes the island nodes on the map.
    /// </summary>
    private void InitIslandNodes()
    {
        GameObject gameManager = GameObject.Find("GameManager");
        IslandManager islandManager = gameManager.GetComponent<IslandManager>();
        
        float maxIslandDistance = 0; // Maximum distance of an island from the center
        
        // Find the maximum distance of an island from the center
        foreach (Vector3 position in islandManager.islandPositions)
        {
            if (position.magnitude > maxIslandDistance)
                maxIslandDistance = position.magnitude;
            Debug.Log("Vector length: " + position.magnitude + "Position: " + position);
        }

        Debug.Log("Max island distance: " + maxIslandDistance);
        
        // Get the map height limit
        
        
        // Scaling factor to keep island nodes within the map
        //float scalingFactor = GetScalingFactor(maxIslandDistance, mapHeightLimit);
        
        // Create a button for each island
        foreach (GameObject island in islandManager.islands)
        {
            Vector2 mapPosition = new Vector2(island.transform.position.x, island.transform.position.z);
            CreateIslandNode(mapPosition);
            islandCount++;
        }
    }

    /// <summary>
    /// Creates an island node on the map.
    /// </summary>
    /// <param name="position">Position of the island node on the 2D map.</param>
    private void CreateIslandNode(Vector2 position)
    {
        GameObject islandNode = Instantiate(islandButtonPrefab, parentPanel);
        islandNode.name = "IslandNode" + islandCount;
        // Adjust the button's position
        RectTransform rectTransform = islandNode.GetComponent<RectTransform>();
        rectTransform.anchoredPosition = position;
    }
    
    private float GetScalingFactor(float currentValue, float maxLimit)
    {
        // If the current value is greater than the max limit, calculate the scaling factor
        if (currentValue > maxLimit)
        {
            return maxLimit / currentValue;
        }
        // Otherwise, return 1 (no scaling needed)
        return 1f;
    }
    
    // Coroutine that waits until the boolean is true
    private IEnumerator WaitForIslandGeneration()
    {
        // Get the IslandManager
        IslandManager islandManager = GameObject.Find("GameManager").GetComponent<IslandManager>();

        // Wait until 'finishedGenerating' of the IslandManager is true
        yield return new WaitUntil(() => islandManager.finishedGenerating);

        // After finishedGenerating is true, initialize the island nodes
        InitIslandNodes();
    }
}
