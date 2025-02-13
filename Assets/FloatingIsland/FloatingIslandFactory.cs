using System;
using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class FloatingIslandFactory : MonoBehaviour
{
    [Header("Grass Top Settings")]
    [Tooltip("Number of segments for the flat top disc")]
    public int grassSegments = 36;
    [Tooltip("Radius of the grass top disc")]
    public float grassRadius = 20f;

    [Header("Rocky Bottom Settings")]
    [Tooltip("Vertical depth of the island (distance from top disc to bottom tip)")]
    public float islandDepth = 15f;
    [Tooltip("Number of full concentric rings for the rocky bottom (excluding the tip)")]
    public int numBottomRings = 4;
    [Tooltip("Frequency of Perlin noise for horizontal variation on the rock bottom")]
    public float noiseFrequency = 2f;
    [Tooltip("Amplitude of Perlin noise for horizontal variation on the rock bottom")]
    public float noiseAmplitude = 1f;
    [Tooltip("Amplitude of Perlin noise for vertical variation on the rock bottom")]
    public float verticalNoiseAmplitude = 1f;

    [Header("Materials")]
    [Tooltip("Material for the grass top")]
    public Material grassMaterial;
    [Tooltip("Material for the rocky bottom")]
    public Material rockMaterial;
    
    
    // Cached reference to the island mesh to allow proper cleanup.
    private Mesh islandMesh;

    void Start()
    {
        // Create default materials if none assigned.
        if (grassMaterial == null)
        {
            grassMaterial = new Material(Shader.Find("Unlit/Color"));
            grassMaterial.color = Color.green;
        }
        if (rockMaterial == null)
        {
            rockMaterial = new Material(Shader.Find("Standard"));
            rockMaterial.color = Color.gray;
        }
        // Assign materials: submesh 0 = grass, submesh 1 = rock.
        GetComponent<MeshRenderer>().materials = new Material[] { grassMaterial, rockMaterial };
        
        gameObject.layer = LayerMask.NameToLayer("Island");
        
        GenerateIsland();
    }


    public void GenerateIsland()
    {
        if (islandMesh != null)
        {
            Destroy(islandMesh);
        }

        islandMesh = GenerateIslandMesh();
        GetComponent<MeshFilter>().mesh = islandMesh;

        // Ensure the MeshCollider is updated
        MeshCollider meshCollider = GetComponent<MeshCollider>();
        if (meshCollider == null)
        {
            meshCollider = gameObject.AddComponent<MeshCollider>();
        }

        meshCollider.sharedMesh = islandMesh;
        meshCollider.convex = false;
    }

    private Mesh GenerateIslandMesh()
    {
        // Lists to hold combined vertex and UV data.
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();

        // Triangle lists for submeshes: 0 = grass top, 1 = rocky bottom.
        List<int> grassTriangles = new List<int>();
        List<int> stoneTriangles = new List<int>();

        // --- Generate Grass Top (Flat Disc) ---
        int grassCenterIndex = vertices.Count;
        vertices.Add(new Vector3(0, 0, 0));
        uvs.Add(new Vector2(0.5f, 0.5f));

        int[] grassEdgeIndices = new int[grassSegments];
        for (int i = 0; i < grassSegments; i++)
        {
            float angle = (2 * Mathf.PI * i) / grassSegments;
            float x = Mathf.Cos(angle) * grassRadius;
            float z = Mathf.Sin(angle) * grassRadius;
            int idx = vertices.Count;
            vertices.Add(new Vector3(x, 0, z));
            uvs.Add(new Vector2((Mathf.Cos(angle) + 1) * 0.5f, (Mathf.Sin(angle) + 1) * 0.5f));
            grassEdgeIndices[i] = idx;
        }

        // Build triangles for the flat top (ensuring correct winding so normals face upward)
        for (int i = 0; i < grassSegments; i++)
        {
            int current = grassEdgeIndices[i];
            int next = grassEdgeIndices[(i + 1) % grassSegments];
            // Note: swapping the last two indices flips the normal to face upward.
            grassTriangles.Add(grassCenterIndex);
            grassTriangles.Add(next);
            grassTriangles.Add(current);
        }

        // --- Generate Rocky Bottom (Cone-Like, with Variation) ---
        int[,] stoneRingIndices = new int[numBottomRings, grassSegments];
        for (int ring = 0; ring < numBottomRings; ring++)
        {
            float t = (float)ring / numBottomRings; // t in [0,1)
            float baseRadius = Mathf.Lerp(grassRadius, 0, t);
            float baseY = Mathf.Lerp(0, -islandDepth, t);
            for (int i = 0; i < grassSegments; i++)
            {
                float angle = (2 * Mathf.PI * i) / grassSegments;
                float noise = 0f;
                float noiseY = 0f;
                if (ring > 0)
                {
                    noise = (Mathf.PerlinNoise(Mathf.Cos(angle) * noiseFrequency + ring, Mathf.Sin(angle) * noiseFrequency + ring) - 0.5f) * noiseAmplitude;
                    noiseY = (Mathf.PerlinNoise(Mathf.Sin(angle) * noiseFrequency + ring, Mathf.Cos(angle) * noiseFrequency + ring + 100) - 0.5f) * verticalNoiseAmplitude;
                }
                float finalRadius = baseRadius + noise;
                float finalY = baseY + noiseY;
                int idx = vertices.Count;
                vertices.Add(new Vector3(Mathf.Cos(angle) * finalRadius, finalY, Mathf.Sin(angle) * finalRadius));
                uvs.Add(new Vector2((Mathf.Cos(angle) + 1) * 0.5f, (Mathf.Sin(angle) + 1) * 0.5f));
                stoneRingIndices[ring, i] = idx;
            }
        }
        int stoneTipIndex = vertices.Count;
        vertices.Add(new Vector3(0, -islandDepth, 0));
        uvs.Add(new Vector2(0.5f, 0.5f));

        // Build triangles for the rocky bottom by connecting rings
        for (int ring = 0; ring < numBottomRings - 1; ring++)
        {
            for (int i = 0; i < grassSegments; i++)
            {
                int next = (i + 1) % grassSegments;
                int a = stoneRingIndices[ring, i];
                int b = stoneRingIndices[ring + 1, i];
                int c = stoneRingIndices[ring, next];
                int d = stoneRingIndices[ring + 1, next];
                stoneTriangles.Add(a);
                stoneTriangles.Add(b);
                stoneTriangles.Add(c);
                stoneTriangles.Add(c);
                stoneTriangles.Add(b);
                stoneTriangles.Add(d);
            }
        }
        // Connect the last ring to the tip.
        int lastRing = numBottomRings - 1;
        for (int i = 0; i < grassSegments; i++)
        {
            int next = (i + 1) % grassSegments;
            int a = stoneRingIndices[lastRing, i];
            int b = stoneTipIndex;
            int c = stoneRingIndices[lastRing, next];
            stoneTriangles.Add(a);
            stoneTriangles.Add(b);
            stoneTriangles.Add(c);
        }

        // Create the mesh and assign the submeshes.
        Mesh mesh = new Mesh();
        mesh.name = "FloatingIsland";
        mesh.vertices = vertices.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.subMeshCount = 2;
        mesh.SetTriangles(grassTriangles, 0);
        mesh.SetTriangles(stoneTriangles, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
