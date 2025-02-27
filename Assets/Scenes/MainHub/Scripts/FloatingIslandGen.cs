using System;
using UnityEngine;
using System.Collections.Generic;
using Random = UnityEngine.Random;

/// <summary>
/// Generates a floating island mesh with a grass top and rocky bottom.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class FloatingIslandGen : MonoBehaviour
{
    [Header("Grass Top Settings")] [Tooltip("Number of segments for the flat top disc (low poly; try 12)")]
    public int grassSegments = 12;

    [Tooltip("Radius of the grass top disc")]
    public float grassRadius = 20f;

    [Header("Rocky Bottom Settings")] [Tooltip("Vertical depth of the island (distance from top disc to bottom tip)")]
    public float islandDepth = 15f;

    [Tooltip("Number of full concentric rings for the rocky bottom (excluding the tip)")]
    public int numBottomRings = 4;

    [Tooltip("Frequency of Perlin noise for horizontal variation on the rock bottom")]
    public float noiseFrequency = 2f;

    [Tooltip("Amplitude of Perlin noise for horizontal variation on the rock bottom")]
    public float noiseAmplitude = 1f;

    [Tooltip("Amplitude of Perlin noise for vertical variation on the rock bottom")]
    public float verticalNoiseAmplitude = 1f;

    [Header("Materials (Vertex Color Based)")] [Tooltip("Material for the grass top (should support vertex colors)")]
    public Material grassMaterial;

    [Tooltip("Material for the rocky bottom (should support vertex colors)")]
    public Material rockMaterial;
    
    [Header("Island Top Prefab")]
    [Tooltip("Prefab to be placed on top of the island (e.g., island top model)")]
    public GameObject islandTopPrefab;
    
    // Cached reference to the island mesh.
    private Mesh islandMesh;

    
    private void OnValidate()
    {
        // Ensure the materials are assigned
        if (grassMaterial == null)
        {
            grassMaterial = new Material(Shader.Find("Unlit/Color"));
            grassMaterial.color = new Color(0.24f, 0.75f, 0.32f); // green
        }

        if (rockMaterial == null)
        {
            rockMaterial = new Material(Shader.Find("Unlit/Color"));
            rockMaterial.color = new Color(0.5f, 0.5f, 0.5f); // gray
        }

        // Assign materials: submesh 0 = grass, submesh 1 = rock.
        GetComponent<MeshRenderer>().materials = new Material[] { grassMaterial, rockMaterial };

        // Regenerate the island mesh to apply changes
        GenerateIsland();
    }
    
    void Start()
    {
        // Create default materials if none assigned using a shader that supports vertex colors.
        if (grassMaterial == null)
        {
            grassMaterial = new Material(Shader.Find("Unlit/Color"));
            grassMaterial.color = new Color(0.24f, 0.75f, 0.32f); // green
        }

        if (rockMaterial == null)
        {
            rockMaterial = new Material(Shader.Find("Unlit/Color"));
            rockMaterial.color = new Color(0.5f, 0.5f, 0.5f); // gray
        }

        // Assign materials: submesh 0 = grass, submesh 1 = rock.
        GetComponent<MeshRenderer>().materials = new Material[] { grassMaterial, rockMaterial };

        // (Optional) Set the GameObject’s layer.
        gameObject.layer = LayerMask.NameToLayer("Island");

        GenerateIsland();
    }

    /// <summary>
    /// Generates the floating island mesh and sets up the mesh collider and island top prefab.
    /// </summary>
    public void GenerateIsland()
    {
        if (islandMesh != null)
        {
            Destroy(islandMesh);
        }

        // Generate the island mesh with shared vertices.
        islandMesh = GenerateIslandMesh();
        // Convert to flat shading (duplicate vertices per triangle) for the low-poly look.
        islandMesh = ConvertToFlatShadedMesh(islandMesh);

        GetComponent<MeshFilter>().mesh = islandMesh;
        
        Transform[] islandTops = transform.GetComponentsInChildren<Transform>(true);
        List<Transform> islandTopList = new List<Transform>();

        foreach (Transform t in islandTops)
        {
            if (t.name == "IslandTop")
            {
                islandTopList.Add(t);
                t.tag = "Island";
                t.gameObject.layer = LayerMask.NameToLayer("Island");
            }
        }

        if (islandTopList.Count > 1)
        {
            DestroyImmediate(islandTopList[1].gameObject);
        }

        // Update (or add) a MeshCollider.
        MeshCollider meshCollider = GetComponent<MeshCollider>();
        if (meshCollider == null)
        {
            meshCollider = gameObject.AddComponent<MeshCollider>();
        }

        meshCollider.sharedMesh = islandMesh;
        meshCollider.convex = false;
        
        // Place the island top prefab on top of the island.
        if (islandTopPrefab != null)
        {
            // Remove any existing island top child (if regenerating the island).
            Transform existingTop = transform.Find("IslandTop");
            if (existingTop != null)
            {
                DestroyImmediate(existingTop.gameObject);
            }
            // Instantiate the island top prefab as a child.
            GameObject islandTopInstance = Instantiate(islandTopPrefab, transform);
            islandTopInstance.name = "IslandTop";
            // Place it just above the grass top (at y = 0) to avoid z-fighting.
            islandTopInstance.transform.localPosition = new Vector3(-2.5f, 5.0f, 0.0f);
      
            // Calculate the desired width (diameter) based on grassRadius.
            float desiredWidth = grassRadius * 2.1f;

            // Combine bounds of all renderers in the prefab.
            Renderer[] renderers = islandTopInstance.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds combinedBounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    combinedBounds.Encapsulate(renderers[i].bounds);
                }
                // Note: combinedBounds is in world space.
                float currentWidth = combinedBounds.size.x;
                // Compute scaling factor.
                float scaleFactor = desiredWidth / currentWidth;
                // Scale the island top accordingly.
                islandTopInstance.transform.localScale *= scaleFactor;
            }
        }
    }

    /// <summary>
    /// Generates the mesh for the floating island, including the grass top and rocky bottom.
    /// </summary>
    /// <returns>The generated island mesh.</returns>
    private Mesh GenerateIslandMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        // We will also assign a vertex color to each vertex.
        List<Color> colors = new List<Color>();

        // Triangle index lists for submeshes:
        List<int> grassTriangles = new List<int>();
        List<int> stoneTriangles = new List<int>();
        
        int grassCenterIndex = vertices.Count;
        vertices.Add(Vector3.zero);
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

        // Build triangles for the flat top (winding order chosen so normals face upward).
        for (int i = 0; i < grassSegments; i++)
        {
            int current = grassEdgeIndices[i];
            int next = grassEdgeIndices[(i + 1) % grassSegments];
            grassTriangles.Add(next);
            grassTriangles.Add(current);
            grassTriangles.Add(grassCenterIndex);
        }

        // Generate Rocky Bottom (a cone-like structure with some noise) ---
        int[,] stoneRingIndices = new int[numBottomRings, grassSegments];
        for (int ring = 0; ring < numBottomRings; ring++)
        {
            float t = (float)ring / numBottomRings;
            float baseRadius = Mathf.Lerp(grassRadius, 0, t);
            float baseY = Mathf.Lerp(0, -islandDepth, t);
            for (int i = 0; i < grassSegments; i++)
            {
                float angle = (2 * Mathf.PI * i) / grassSegments;
                float noise = 0f;
                float noiseY = 0f;
                if (ring > 0)
                {
                    noise = (Mathf.PerlinNoise(Mathf.Cos(angle) * noiseFrequency + ring,
                        Mathf.Sin(angle) * noiseFrequency + ring) - 0.5f) * noiseAmplitude;
                    noiseY = (Mathf.PerlinNoise(Mathf.Sin(angle) * noiseFrequency + ring,
                        Mathf.Cos(angle) * noiseFrequency + ring + 100) - 0.5f) * verticalNoiseAmplitude;
                }

                float finalRadius = baseRadius + noise;
                float finalY = baseY + noiseY;
                int idx = vertices.Count;
                vertices.Add(new Vector3(Mathf.Cos(angle) * finalRadius, finalY, Mathf.Sin(angle) * finalRadius));
                uvs.Add(new Vector2((Mathf.Cos(angle) + 1) * 0.5f, (Mathf.Sin(angle) + 1) * 0.5f));
                stoneRingIndices[ring, i] = idx;
            }
        }

        // Add the tip of the cone.
        int stoneTipIndex = vertices.Count;
        vertices.Add(new Vector3(0, -islandDepth, 0));
        uvs.Add(new Vector2(0.5f, 0.5f));

        // Build triangles for the rocky bottom by connecting each ring.
        for (int ring = 0; ring < numBottomRings - 1; ring++)
        {
            for (int i = 0; i < grassSegments; i++)
            {
                int next = (i + 1) % grassSegments;
                int a = stoneRingIndices[ring, i];
                int b = stoneRingIndices[ring + 1, i];
                int c = stoneRingIndices[ring, next];
                int d = stoneRingIndices[ring + 1, next];
                stoneTriangles.Add(d);
                stoneTriangles.Add(b);
                stoneTriangles.Add(c);
                stoneTriangles.Add(c);
                stoneTriangles.Add(b);
                stoneTriangles.Add(a);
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
            stoneTriangles.Add(c);
            stoneTriangles.Add(b);
            stoneTriangles.Add(a);
        }

        // --- Assign Vertex Colors for a Gradient ---
        // For the grass top: based on radial distance from the center.
        // For the rock bottom: based on height (from 0 at the top to -islandDepth at the tip).
        // Note: The grass top vertices are the first (1 + grassSegments) vertices.
        int grassVertexCount = 1 + grassSegments;
        for (int i = 0; i < vertices.Count; i++)
        {
            if (i < grassVertexCount)
            {
                // Grass vertex: compute factor from center (bright) to edge (dark green).
                Vector3 v = vertices[i];
                float dist = new Vector2(v.x, v.z).magnitude;
                float t = Mathf.Clamp01(dist / grassRadius);
                Color innerGrass = new Color(0.5f, 1f, 0.5f); // bright green
                Color outerGrass = new Color(0f, 0.5f, 0f); // dark green
                colors.Add(Color.Lerp(innerGrass, outerGrass, t));
            }
            else
            {
                // Rocky bottom vertex: compute factor based on y-position.
                Vector3 v = vertices[i];
                float t = Mathf.Clamp01((0 - v.y) / islandDepth);
                Color topRock = new Color(0.8f, 0.8f, 0.8f); // light gray
                Color bottomRock = new Color(0.3f, 0.3f, 0.3f); // dark gray
                colors.Add(Color.Lerp(topRock, bottomRock, t));
            }
        }

        // Create the combined mesh.
        Mesh mesh = new Mesh();
        mesh.name = "FloatingIsland";
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colors);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(grassTriangles, 0);
        mesh.SetTriangles(stoneTriangles, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>
    /// Converts a mesh with shared vertices into one with flat shading (each triangle has its own vertices).
    /// </summary>
    /// <param name="mesh">The original mesh with shared vertices.</param>
    /// <returns>The flat-shaded mesh.</returns>
    private Mesh ConvertToFlatShadedMesh(Mesh mesh)
    {
        Vector3[] originalVertices = mesh.vertices;
        Vector2[] originalUVs = mesh.uv;
        Color[] originalColors = mesh.colors;
        int subMeshCount = mesh.subMeshCount;

        List<Vector3> flatVertices = new List<Vector3>();
        List<Vector2> flatUVs = new List<Vector2>();
        List<Color> flatColors = new List<Color>();
        List<Vector3> flatNormals = new List<Vector3>();
        List<int>[] flatTriangles = new List<int>[subMeshCount];
        for (int s = 0; s < subMeshCount; s++)
        {
            flatTriangles[s] = new List<int>();
            int[] tris = mesh.GetTriangles(s);
            for (int i = 0; i < tris.Length; i += 3)
            {
                int i0 = tris[i];
                int i1 = tris[i + 1];
                int i2 = tris[i + 2];
                Vector3 v0 = originalVertices[i0];
                Vector3 v1 = originalVertices[i1];
                Vector3 v2 = originalVertices[i2];
                // Calculate the face’s normal.
                Vector3 faceNormal = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                int newIndex = flatVertices.Count;
                flatVertices.Add(v0);
                flatVertices.Add(v1);
                flatVertices.Add(v2);
                flatUVs.Add(originalUVs[i0]);
                flatUVs.Add(originalUVs[i1]);
                flatUVs.Add(originalUVs[i2]);
                flatColors.Add(originalColors[i0]);
                flatColors.Add(originalColors[i1]);
                flatColors.Add(originalColors[i2]);
                flatNormals.Add(faceNormal);
                flatNormals.Add(faceNormal);
                flatNormals.Add(faceNormal);
                flatTriangles[s].Add(newIndex);
                flatTriangles[s].Add(newIndex + 1);
                flatTriangles[s].Add(newIndex + 2);
            }
        }

        Mesh flatMesh = new Mesh();
        flatMesh.name = mesh.name + "_flat";
        flatMesh.SetVertices(flatVertices);
        flatMesh.SetUVs(0, flatUVs);
        flatMesh.SetColors(flatColors);
        flatMesh.SetNormals(flatNormals);
        flatMesh.subMeshCount = subMeshCount;

        for (int s = 0; s < subMeshCount; s++)
        {
            flatMesh.SetTriangles(flatTriangles[s], s);
        }

        flatMesh.RecalculateBounds();
        return flatMesh;
    }
}
    
    
       
    
    