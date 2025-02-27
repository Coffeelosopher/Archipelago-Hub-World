using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class IslandPreviewWindow : EditorWindow
{
    public static FloatingIslandGen currentIsland;
    public GameObject islandPrefab;

    // Slider-controlled parameters with default values.
    private int grassSegments = 35;
    private float grassRadius = 55f;
    private float islandDepth = 60f;
    private int numBottomRings = 8;
    private float noiseFrequency = 26f;
    private float noiseAmplitude = 26f;
    private float verticalNoiseAmplitude = 5f;

    [MenuItem("Tools/Island Preview")]
    public static void ShowWindow()
    {
        var window = GetWindow<IslandPreviewWindow>("Island Preview");
        window.minSize = new Vector2(300, 300);
        window.Show();
    }

    private void OnEnable()
    {
        // Load the island prefab from the specified path.
        islandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IslandEditor/MainPrefab/IslandPrefab.prefab");
        if (islandPrefab != null)
        {
            // Create a new empty scene.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GenerateIsland();
        }
        else
        {
            Debug.LogError("Island prefab not found at specified path!");
        }
        
        CreateLight();
    }

    private void OnDisable()
    {
        if (currentIsland != null)
        {
            DestroyImmediate(currentIsland.gameObject);
        }
    }

    private GameObject lightGameObject;

   
    public void CreateLight()
    {
        // Create a new GameObject for the light source.
        GameObject lightGameObject = new GameObject("Scene Light");
        Light lightComp = lightGameObject.AddComponent<Light>();
        lightComp.type = LightType.Directional;
        lightComp.intensity = 1f;
        lightGameObject.transform.position = new Vector3(0, 10, 0);
        lightGameObject.transform.rotation = Quaternion.Euler(50, -30, 0);
    }

private void GenerateIsland()
{
    // If an island already exists, update its parameters.
    if (currentIsland != null)
    {
        UpdateIslandParameters();
        return;
    }

    if (islandPrefab == null)
    {
        Debug.LogError("No island prefab assigned!");
        return;
    }

    // Instantiate the island prefab into the current (empty) scene.
    GameObject islandInstance = (GameObject)PrefabUtility.InstantiatePrefab(islandPrefab);
    PrefabUtility.UnpackPrefabInstance(islandInstance, PrefabUnpackMode.Completely, InteractionMode.UserAction);
    currentIsland = islandInstance.GetComponent<FloatingIslandGen>();

    if (currentIsland != null)
    {
        // Set the island parameters based on the slider values.
        UpdateIslandParameters();
        // Regenerate the island with the new parameters.
        currentIsland.GenerateIsland();
    }
    else
    {
        Debug.LogError("FloatingIslandGen component not found on the instantiated prefab.");
    }

    // Create a new GameObject for the light source if it doesn't exist.
    if (lightGameObject == null)
    {
        lightGameObject = new GameObject("Scene Light");
        Light lightComp = lightGameObject.AddComponent<Light>();
        lightComp.type = LightType.Directional;
        lightComp.intensity = 1f;
        lightGameObject.transform.position = new Vector3(0, 10, 0);
        lightGameObject.transform.rotation = Quaternion.Euler(50, -30, 0);
    }
}

private void UpdateIslandParameters()
{
    if (currentIsland != null)
    {
        currentIsland.grassSegments = grassSegments;
        currentIsland.grassRadius = grassRadius;
        currentIsland.islandDepth = islandDepth;
        currentIsland.numBottomRings = numBottomRings;
        currentIsland.noiseFrequency = noiseFrequency;
        currentIsland.noiseAmplitude = noiseAmplitude;
        currentIsland.verticalNoiseAmplitude = verticalNoiseAmplitude;

        // Regenerate the island with the new parameters.
        currentIsland.GenerateIsland();
    }
}

private void OnGUI()
{
    // Button to clear the current scene and create a new island in an empty scene.
    if (GUILayout.Button("New Empty Scene Island"))
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GenerateIsland();
    }
    
    // Display sliders for each parameter.
    EditorGUI.BeginChangeCheck();
    grassSegments = EditorGUILayout.IntSlider("Grass Segments", grassSegments, 4, 30);
    grassRadius = EditorGUILayout.Slider("Grass Radius", grassRadius, 50f, 60f);
    islandDepth = EditorGUILayout.Slider("Island Depth", islandDepth, 40f, 150f);
    numBottomRings = EditorGUILayout.IntSlider("Bottom Rings", numBottomRings, 3, 20);
    noiseFrequency = EditorGUILayout.Slider("Noise Frequency", noiseFrequency, 2f, 100f);
    noiseAmplitude = EditorGUILayout.Slider("Noise Amplitude", noiseAmplitude, 2f, 50f);
    verticalNoiseAmplitude = EditorGUILayout.Slider("Vertical Noise Amp", verticalNoiseAmplitude, 1f, 10f);

    // If any slider changes, update the island parameters.
    if (EditorGUI.EndChangeCheck())
    {
        UpdateIslandParameters();
    }
}
}
