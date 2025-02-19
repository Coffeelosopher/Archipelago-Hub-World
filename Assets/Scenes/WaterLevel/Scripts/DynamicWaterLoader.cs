using System.Collections.Generic;
using UnityEngine;

public class DynamicWaterLoader : MonoBehaviour
{
    public GameObject waterChunkPrefab;
    public float chunkSize = 100f; // Match your quad's size
    public int viewDistance = 2; // Chunks loaded in all directions

    public Transform player;
    private Vector2Int currentPlayerChunk;
    private Dictionary<Vector2Int, GameObject> loadedChunks = new Dictionary<Vector2Int, GameObject>();

    void Start()
    {
        // player = GameObject.FindGameObjectWithTag("Player").transform; // Assign your player's tag
        //UpdateCurrentChunk();
        LoadSurroundingChunks();
    }

    void Update()
    {
        Debug.Log("Player position: " + player.position);
        Vector2Int playerChunk = GetChunkCoordinate(player.position);
        if (playerChunk != currentPlayerChunk)
        {
            currentPlayerChunk = playerChunk;
            LoadSurroundingChunks();
        }
    }

    Vector2Int GetChunkCoordinate(Vector3 position)
    {
        int x = Mathf.FloorToInt(position.x / chunkSize);
        int z = Mathf.FloorToInt(position.z / chunkSize);
        return new Vector2Int(x, z);
    }

    void LoadSurroundingChunks()
    {
        HashSet<Vector2Int> activeChunks = new HashSet<Vector2Int>();

        // Determine chunks to load
        for (int xOffset = -viewDistance; xOffset <= viewDistance; xOffset++)
        {
            for (int zOffset = -viewDistance; zOffset <= viewDistance; zOffset++)
            {
                Vector2Int chunkCoord = new Vector2Int(
                    currentPlayerChunk.x + xOffset,
                    currentPlayerChunk.y + zOffset
                );
                activeChunks.Add(chunkCoord);

                if (!loadedChunks.ContainsKey(chunkCoord))
                {
                    Vector3 spawnPos = new Vector3(
                        chunkCoord.x * chunkSize,
                        0,
                        chunkCoord.y * chunkSize
                    );
                    GameObject newChunk = Instantiate(waterChunkPrefab, spawnPos, Quaternion.identity, transform);
                    loadedChunks.Add(chunkCoord, newChunk);
                }
            }
        }

        // Unload distant chunks
        List<Vector2Int> chunksToRemove = new List<Vector2Int>();
        foreach (KeyValuePair<Vector2Int, GameObject> chunk in loadedChunks)
        {
            if (!activeChunks.Contains(chunk.Key))
            {
                Destroy(chunk.Value);
                chunksToRemove.Add(chunk.Key);
            }
        }
        foreach (Vector2Int chunkKey in chunksToRemove)
        {
            loadedChunks.Remove(chunkKey);
        }
    }
}