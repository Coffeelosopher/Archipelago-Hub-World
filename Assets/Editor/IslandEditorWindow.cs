using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

public class IslandPreviewWindow : EditorWindow
{
    private Camera previewCamera;
    private RenderTexture previewTexture;
    // Holds the current island instance (which should have a FloatingIslandGen component)
    public static FloatingIslandGen currentIsland;

    // Optional: a reference to the prefab (can be assigned manually if desired)
    public GameObject islandPrefab;

    [MenuItem("Tools/Island Preview")]
    public static void ShowWindow()
    {
        var window = GetWindow<IslandPreviewWindow>("Island Preview");
        window.minSize = new Vector2(300, 300);
        window.Show();
    }

    private void OnEnable()
    {
        islandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scenes/MainHub/Prefabs/IslandPrefab 1.prefab");
        // Create a new scene and set it active
        CreateNewScene();
        InitializePreviewCamera();
        // If a prefab has been assigned in this window, generate the island automatically.
        Debug.Log("Island prefab: " + islandPrefab);
        if (islandPrefab != null)
        {
            Debug.Log("Generating island with prefab...");
            GenerateIsland();
        }
        EditorApplication.update += UpdatePreview;
    }

    private void OnDisable()
    {
        if (previewCamera != null)
        {
            DestroyImmediate(previewCamera.gameObject);
        }
        if (previewTexture != null)
        {
            RenderTexture.ReleaseTemporary(previewTexture);
        }
        EditorApplication.update -= UpdatePreview;
    }

    private void CreateNewScene()
    {
        // Create and activate a new scene
        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SetActiveScene(newScene);

        // Add a directional light to the scene
        GameObject lightGO = new GameObject("Directional Light");
        Light light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);
    }

    private void InitializePreviewCamera()
    {
        // Create a camera for the preview
        GameObject cameraGO = new GameObject("Preview Camera");
        cameraGO.hideFlags = HideFlags.HideAndDontSave;
        previewCamera = cameraGO.AddComponent<Camera>();
        previewCamera.orthographic = true;
        previewCamera.orthographicSize = 50f;
        previewCamera.transform.position = new Vector3(0, 100, 0);
        previewCamera.transform.rotation = Quaternion.Euler(90, 0, 0);
        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = new Color(0.1f, 0.1f, 0.1f, 1f);

        // Create a RenderTexture for this camera
        previewTexture = RenderTexture.GetTemporary(512, 512, 16);
        previewCamera.targetTexture = previewTexture;
    }

    private void GenerateIsland()
    {
        if (islandPrefab == null)
        {
            Debug.LogError("No island prefab assigned!");
            return;
        }

        // Instantiate the prefab using PrefabUtility (to keep the prefab connection)
        GameObject islandInstance = (GameObject)PrefabUtility.InstantiatePrefab(islandPrefab);
        FloatingIslandGen generator = islandInstance.GetComponent<FloatingIslandGen>();
        
        if (generator != null)
        {
            Debug.Log("Generating island with random parameters...");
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

    /// <summary>
    /// Regenerates the island with new parameters.
    /// </summary>
    /// <param name="prefab">Island prefab to instantiate.</param>
    /// <param name="grassRadius">New grass radius value.</param>
    /// <param name="height">New island height value.</param>
    public static void RegenerateIsland(GameObject prefab, float grassRadius, float height)
    {
        if (prefab == null)
        {
            Debug.LogError("Island prefab is null.");
            return;
        }

        // If an island instance already exists, remove it
        if (currentIsland != null)
        {
            DestroyImmediate(currentIsland.gameObject);
        }

        // Instantiate the new island prefab
        GameObject islandInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        currentIsland = islandInstance.GetComponent<FloatingIslandGen>();
        if (currentIsland == null)
        {
            currentIsland = islandInstance.AddComponent<FloatingIslandGen>();
        }

        // Set island parameters (ensure your FloatingIslandGen defines these)
        currentIsland.grassRadius = grassRadius;
        currentIsland.islandDepth = height;

        // Generate or regenerate the island
        currentIsland.GenerateIsland();
    }

    private void UpdatePreview()
    {
        if (currentIsland != null && previewCamera != null)
        {
            // Focus the camera on the island – adjust as needed
            Vector3 islandCenter = currentIsland.transform.position +
                                     new Vector3(currentIsland.grassRadius / 2f, 0, currentIsland.grassRadius / 2f);
            previewCamera.transform.position = islandCenter + new Vector3(0, 100, 0);
            previewCamera.orthographicSize = currentIsland.grassRadius / 2f;
        }
    }

    private void OnGUI()
    {
        // Ensure the preview texture is valid
        if (previewTexture == null || previewCamera == null)
        {
            InitializePreviewCamera();
        }
        if (previewTexture != null)
        {
            // Draw the RenderTexture in the editor window
            Rect rect = GUILayoutUtility.GetRect(position.width, position.height);
            GUI.DrawTexture(rect, previewTexture, ScaleMode.ScaleToFit);
        }
        if (GUILayout.Button("Generate Island (using prefab)"))
        {
            GenerateIsland();
        }
    }
}

public class SceneLoaderWindow2 : EditorWindow
{
    private GameObject islandPrefab;
    private float grassRadius = 50f;
    private float islandHeight = 20f;

    [MenuItem("Tools/Level Creator")]
    public static void ShowWindow()
    {
        DockWindow();
    }

    public static void DockWindow()
    {
        // Get the Inspector window type to dock next to it
        Type inspectorType = Type.GetType("UnityEditor.InspectorWindow,UnityEditor.dll");

        if (inspectorType != null)
        {
            var window = GetWindow<SceneLoaderWindow2>("Level Creator", true, inspectorType);
            window.titleContent = new GUIContent("Level Creator");
        }
        else
        {
            Debug.LogError("InspectorWindow type not found!");
            GetWindow<SceneLoaderWindow2>("Level Creator");
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Island Settings", EditorStyles.boldLabel);

        // Allow assignment of the island prefab
        islandPrefab = (GameObject)EditorGUILayout.ObjectField("Island Prefab", islandPrefab, typeof(GameObject), false);

        // Sliders to adjust island parameters
        grassRadius = EditorGUILayout.Slider("Grass Radius", grassRadius, 10f, 200f);
        islandHeight = EditorGUILayout.Slider("Island Height", islandHeight, 1f, 100f);

        if (GUILayout.Button("Regenerate Island"))
        {
            if (islandPrefab == null)
            {
                Debug.LogError("Please assign an island prefab.");
            }
            else
            {
                IslandPreviewWindow.RegenerateIsland(islandPrefab, grassRadius, islandHeight);
            }
        }
    }
}

public class CombinedIslandTool
{
    // Hardcoded asset path for your island prefab – adjust as necessary.
    private const string islandPrefabPath = "Assets/Scenes/MainHub/Prefabs/IslandPrefab 1.prefab";
    private const float defaultGrassRadius = 50f;
    private const float defaultIslandHeight = 20f;

    [MenuItem("Tools/Open Combined Island Tool")]
    public static void OpenCombinedIslandTool()
    {
        // 1. Open the preview window.
        IslandPreviewWindow.ShowWindow();

        // 2. Load the hardcoded island prefab.
        GameObject islandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(islandPrefabPath);
        if (islandPrefab == null)
        {
            Debug.LogError($"Island prefab not found at path: {islandPrefabPath}");
        }
        else
        {
            // Instantiate the prefab with default values.
            IslandPreviewWindow.RegenerateIsland(islandPrefab, defaultGrassRadius, defaultIslandHeight);
        }

        // 3. Open and dock the level creator window.
        SceneLoaderWindow2.DockWindow();
    }
}
