using UnityEngine;
using Unity.Jobs;
using Unity.Collections;
using Unity.Burst;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class CartoonyWater : MonoBehaviour
{
    [Header("Mesh Settings")]
    public float sizeX = 10f;
    public float sizeZ = 10f;
    public float cellSize = 1f;

    [Header("Wave Settings")]
    public float waveAmplitude = 0.2f;
    public float waveFrequency = 1f;
    public float waveSpeed = 1f;

    [Header("Color Settings")]
    public Gradient waterColorGradient;
    public bool updateVertexColors = true;

    private Mesh mesh;
    private Vector3[] baseVertices;
    private NativeArray<Vector3> nativeVertices;
    private NativeArray<Vector3> displacedVertices;
    private Color[] vertexColors;

    private JobHandle waveJobHandle;

    void Start()
    {
        GenerateMesh();
        ConvertToLowPoly(mesh);

        baseVertices = mesh.vertices;
        displacedVertices = new NativeArray<Vector3>(baseVertices.Length, Allocator.Persistent);
        nativeVertices = new NativeArray<Vector3>(baseVertices.Length, Allocator.Persistent);
        vertexColors = new Color[baseVertices.Length];

        for (int i = 0; i < baseVertices.Length; i++)
        {
            nativeVertices[i] = baseVertices[i];
        }
    }

    void Update()
    {
        WaveJob waveJob = new WaveJob
        {
            baseVertices = nativeVertices,
            displacedVertices = displacedVertices,
            time = Time.time,
            amplitude = waveAmplitude,
            frequency = waveFrequency,
            speed = waveSpeed
        };

        waveJobHandle = waveJob.Schedule(baseVertices.Length, 64);
    }

    void LateUpdate()
    {
        waveJobHandle.Complete();
        mesh.vertices = displacedVertices.ToArray();
        mesh.RecalculateNormals();

        if (updateVertexColors && waterColorGradient != null)
        {
            for (int i = 0; i < displacedVertices.Length; i += 3)
            {
                float avgWave = (displacedVertices[i].y +
                                 displacedVertices[i + 1].y +
                                 displacedVertices[i + 2].y) / 3f;
                float t = Mathf.InverseLerp(-2f * waveAmplitude, 2f * waveAmplitude, avgWave);
                Color color = waterColorGradient.Evaluate(t);
                vertexColors[i] = vertexColors[i + 1] = vertexColors[i + 2] = color;
            }
            mesh.colors = vertexColors;
        }
    }

    void OnDestroy()
    {
        if (displacedVertices.IsCreated) displacedVertices.Dispose();
        if (nativeVertices.IsCreated) nativeVertices.Dispose();
    }

    [BurstCompile]
    struct WaveJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<Vector3> baseVertices;
        public NativeArray<Vector3> displacedVertices;
        public float time;
        public float amplitude;
        public float frequency;
        public float speed;

        public void Execute(int i)
        {
            Vector3 vertex = baseVertices[i];
            float waveX = Mathf.Sin((vertex.x + time * speed) * frequency);
            float waveZ = Mathf.Cos((vertex.z + time * speed) * frequency);
            displacedVertices[i] = new Vector3(vertex.x, (waveX + waveZ) * amplitude, vertex.z);
        }
    }

    void GenerateMesh()
    {
        int resX = Mathf.RoundToInt(sizeX / cellSize);
        int resZ = Mathf.RoundToInt(sizeZ / cellSize);
        int vertX = resX + 1;
        int vertZ = resZ + 1;
        Vector3[] vertices = new Vector3[vertX * vertZ];
        int[] triangles = new int[resX * resZ * 6];

        for (int z = 0; z < vertZ; z++)
        {
            for (int x = 0; x < vertX; x++)
            {
                float posX = ((float)x / resX - 0.5f) * sizeX;
                float posZ = ((float)z / resZ - 0.5f) * sizeZ;
                vertices[z * vertX + x] = new Vector3(posX, 0, posZ);
            }
        }

        int triIndex = 0;
        for (int z = 0; z < resZ; z++)
        {
            for (int x = 0; x < resX; x++)
            {
                int bottomLeft = z * vertX + x;
                int bottomRight = bottomLeft + 1;
                int topLeft = bottomLeft + vertX;
                int topRight = topLeft + 1;

                triangles[triIndex++] = bottomLeft;
                triangles[triIndex++] = topLeft;
                triangles[triIndex++] = bottomRight;
                triangles[triIndex++] = bottomRight;
                triangles[triIndex++] = topLeft;
                triangles[triIndex++] = topRight;
            }
        }

        mesh = new Mesh { name = "Cartoony Water Mesh" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();

        GetComponent<MeshFilter>().mesh = mesh;
    }

    void ConvertToLowPoly(Mesh mesh)
    {
        Vector3[] oldVertices = mesh.vertices;
        int[] triangles = mesh.triangles;

        Vector3[] newVertices = new Vector3[triangles.Length];
        int[] newTriangles = new int[triangles.Length];

        for (int i = 0; i < triangles.Length; i++)
        {
            newVertices[i] = oldVertices[triangles[i]];
            newTriangles[i] = i;
        }

        mesh.vertices = newVertices;
        mesh.triangles = newTriangles;
        mesh.RecalculateNormals();
    }
}
