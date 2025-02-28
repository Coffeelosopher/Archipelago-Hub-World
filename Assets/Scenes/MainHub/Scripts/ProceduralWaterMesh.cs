using UnityEngine;

/// <summary>
/// Class responsible for generating and managing a procedural water mesh.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
public class ProceduralWaterMesh : MonoBehaviour
{
    [Header("Mesh Settings")]
    [Tooltip("Total width of the water plane in world units.")]
    public float sizeX = 2000f;
    [Tooltip("Total length of the water plane in world units.")]
    public float sizeZ = 2000f;
    [Tooltip("Spacing between vertices (cell size). Smaller values give more detail.")]
    public float cellSize = 10f; // Adjust this for more/less detail

    private Mesh mesh;

    private BoxCollider boxCollider;
    void Start()
    {
        GenerateMesh();
        ConvertToLowPoly(mesh);
        
        boxCollider = gameObject.AddComponent<BoxCollider>();
        boxCollider.size = new Vector3(sizeX, 20, sizeZ);
    }

    /// <summary>
    /// Generates a grid mesh based on the provided dimensions and cell size.
    /// </summary>
    void GenerateMesh()
    {
        int resX = Mathf.RoundToInt(sizeX / cellSize);
        int resZ = Mathf.RoundToInt(sizeZ / cellSize);
        int vertCountX = resX + 1;
        int vertCountZ = resZ + 1;
        Vector3[] vertices = new Vector3[vertCountX * vertCountZ];
        int[] triangles = new int[resX * resZ * 6];

        // Create vertices centered at the origin.
        for (int z = 0; z < vertCountZ; z++)
        {
            for (int x = 0; x < vertCountX; x++)
            {
                float posX = ((float)x / resX - 0.5f) * sizeX;
                float posZ = ((float)z / resZ - 0.5f) * sizeZ;
                vertices[z * vertCountX + x] = new Vector3(posX, 0, posZ);
            }
        }

        // Create two triangles per grid cell.
        int triIndex = 0;
        for (int z = 0; z < resZ; z++)
        {
            for (int x = 0; x < resX; x++)
            {
                int bottomLeft = z * vertCountX + x;
                int bottomRight = bottomLeft + 1;
                int topLeft = bottomLeft + vertCountX;
                int topRight = topLeft + 1;

                // First triangle
                triangles[triIndex++] = bottomLeft;
                triangles[triIndex++] = topLeft;
                triangles[triIndex++] = bottomRight;
                // Second triangle
                triangles[triIndex++] = bottomRight;
                triangles[triIndex++] = topLeft;
                triangles[triIndex++] = topRight;
            }
        }

        mesh = new Mesh();
        mesh.name = "Procedural Water Mesh";
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds(); // Update mesh bounds so Unity culling sees the full area

        GetComponent<MeshFilter>().mesh = mesh;
    }

    /// <summary>
    /// Converts the mesh into a low-poly version by duplicating vertices per triangle.
    /// This allows each triangle to have flat shading.
    /// </summary>
    void ConvertToLowPoly(Mesh mesh)
    {
        Vector3[] oldVertices = mesh.vertices;
        int[] tris = mesh.triangles;

        Vector3[] newVertices = new Vector3[tris.Length];
        int[] newTriangles = new int[tris.Length];

        for (int i = 0; i < tris.Length; i++)
        {
            newVertices[i] = oldVertices[tris[i]];
            newTriangles[i] = i;
        }

        mesh.vertices = newVertices;
        mesh.triangles = newTriangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds(); // Ensure bounds update after converting to low-poly
    }
}
