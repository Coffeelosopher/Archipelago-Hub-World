using UnityEngine;

public class FloatingIslandRandomizer : MonoBehaviour
{
    public GameObject islandPrefab;
    public int islandCount = 25; // Number of islands to generate
    public float radius = 1000f; // Radius of the circle
    public float minHeight = 10f; // Minimum height for islands
    public float maxHeight = 50f; // Maximum height for islands

    void Start()
    {
        GenerateIslandsInCircle();
    }

    void GenerateIslandsInCircle()
    {
        if (islandPrefab == null)
        {
            Debug.LogError("islandPrefab is not assigned.");
            return;
        }

        for (int i = 0; i < islandCount; i++)
        {
            // Random angle and distance for each island
            float angle = Random.Range(0f, Mathf.PI * 2);
            float distance = Random.Range(0f, radius);
            float xPos = Mathf.Cos(angle) * distance;
            float zPos = Mathf.Sin(angle) * distance;
            float yPos = Random.Range(minHeight, maxHeight);
            Vector3 position = new Vector3(xPos, yPos, zPos);

            // Instantiate the island
            GameObject island = Instantiate(islandPrefab, position, Quaternion.identity);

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
    }
}