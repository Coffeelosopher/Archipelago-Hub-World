using UnityEngine;

public class FloatingIslandGridManager : MonoBehaviour
{
    public GameObject islandPrefab;
    public int gridSize = 5; // 5x5 grid
    public float spacing = 1000f; // Space between islands

    void Start()
    {
        GenerateIslandGrid();
    }

    void GenerateIslandGrid()
    {
        if (islandPrefab == null)
        {
            //Debug.LogError("islandPrefab is not assigned.");
            return;
        }

        for (int i = 0; i < gridSize; i++)
        {
            for (int j = 0; j < gridSize; j++)
            {
                // Random position for each island
                float xPos = i * spacing;
                float zPos = j * spacing;
                Vector3 position = new Vector3(xPos, 0, zPos);

                // Instantiate the island
                GameObject island = Instantiate(islandPrefab, position, Quaternion.identity);

                FloatingIslandFactory generator = island.GetComponent<FloatingIslandFactory>();
                if (generator != null)
                {
                    generator.grassSegments = Random.Range(6, 12);
                    generator.grassRadius = Random.Range(10f, 10f);
                    generator.islandDepth = Random.Range(10f, 20f);
                    generator.numBottomRings = Random.Range(3, 6);
                    generator.noiseFrequency = Random.Range(3f, 6f);
                    generator.noiseAmplitude = Random.Range(3f, 6f);
                    generator.verticalNoiseAmplitude = Random.Range(1f, 4f);
                    generator.GenerateIsland(); 
                }
            }
        }
    }
}
