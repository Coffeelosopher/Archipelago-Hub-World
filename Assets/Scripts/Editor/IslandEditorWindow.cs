using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// IslandPreviewWindow is an EditorWindow that provides a preview of an island.
/// </summary>
public class IslandPreviewWindow : EditorWindow
{
    public static FloatingIslandGen currentIsland;
    public GameObject islandPrefab;
    private GameObject playerCharacterPrefab;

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

    [Header("Prop Settings")] [SerializeField]
    private string propsFolderPath = "Assets/IslandEditor/Props";

    private List<GameObject> propPrefabs = new List<GameObject>();
    private Vector2 propsScrollPos;
    private const int GRID_CELL_SIZE = 80;


    private void OnEnable()
    {
        // Load the island prefab from the specified path.
        islandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IslandEditor/MainPrefab/IslandPrefab.prefab");
        if (islandPrefab != null)
        {
            Debug.Log("Island prefab loaded successfully!");
        }
        else
        {
            Debug.LogError("Island prefab not found at specified path!");
        }
        
        playerCharacterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scenes/MainHub/Player/Player.prefab");

        CreateLight();
        LoadPropPrefabs();
    }

    private void LoadPropPrefabs()
    {
        propPrefabs.Clear();
        if (!AssetDatabase.IsValidFolder(propsFolderPath))
        {
            Debug.LogError("Invalid props folder path!");
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { propsFolderPath });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) propPrefabs.Add(prefab);
        }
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
        lightGameObject.transform.position = new Vector3(0, 50, 0);
        lightGameObject.transform.rotation = Quaternion.Euler(50, -30, 0);
    }

    /// <summary>
    /// Generates the island using the assigned prefab.
    /// </summary>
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
        currentIsland.tag = "Island";
        currentIsland.gameObject.layer = LayerMask.NameToLayer("Island");
        try
        {

            // Instantiate the player character prefab into the current (empty) scene.
            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerCharacterPrefab);
            PrefabUtility.UnpackPrefabInstance(playerInstance, PrefabUnpackMode.Completely, InteractionMode.UserAction);
            playerInstance.transform.position = new Vector3(0, 20, 0);

        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }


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

        
        if(lightGameObject == null)
        {
            CreateLight();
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
            
            Transform[] islandTops = currentIsland.GetComponentsInChildren<Transform>(true);
            List<Transform> islandTopList = new List<Transform>();

            foreach (Transform t in islandTops)
            {
                if (t.name == "IslandTop")
                {
                    islandTopList.Add(t);
                }
            }

            if (islandTopList.Count > 1)
            {
                DestroyImmediate(islandTopList[1].gameObject);
            }
        }
    }

    private void DrawPropLibrary()
    {
        GUILayout.Space(20);
        GUILayout.Label("Prop Library", EditorStyles.boldLabel);

        // Refresh button
        if (GUILayout.Button("Refresh Props", GUILayout.Width(100)))
        {
            LoadPropPrefabs();
        }

        propsScrollPos = EditorGUILayout.BeginScrollView(propsScrollPos);

        int columns = Mathf.FloorToInt(position.width / GRID_CELL_SIZE);
        int rows = Mathf.CeilToInt(propPrefabs.Count / (float)columns);

        for (int i = 0; i < propPrefabs.Count; i++)
        {
            if (i % columns == 0) EditorGUILayout.BeginHorizontal();

            DrawPropButton(propPrefabs[i]);

            if (i % columns == columns - 1 || i == propPrefabs.Count - 1)
                EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawPropButton(GameObject prefab)
    {
        if (prefab == null) return;

        // Get preview texture
        Texture2D preview = AssetPreview.GetAssetPreview(prefab) ??
                            AssetPreview.GetMiniThumbnail(prefab);

        // Create clickable preview box
        GUILayout.BeginVertical(GUILayout.Width(GRID_CELL_SIZE));
        if (GUILayout.Button(preview, GUILayout.Width(GRID_CELL_SIZE),
                GUILayout.Height(GRID_CELL_SIZE)))
        {
            // Instantiate on click (optional)
            InstantiateProp(prefab);
        }

        // Handle drag and drop
        Rect rect = GUILayoutUtility.GetLastRect();
        if (Event.current.type == EventType.MouseDrag && rect.Contains(Event.current.mousePosition))
        {
            DragAndDrop.PrepareStartDrag();
            DragAndDrop.objectReferences = new Object[] { prefab };
            DragAndDrop.StartDrag("Dragging Prop");
            Event.current.Use();
        }

        // Display name
        GUIStyle labelStyle = new GUIStyle(EditorStyles.miniLabel)
        {
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };
        EditorGUILayout.LabelField(prefab.name, labelStyle);
        GUILayout.EndVertical();
    }

    private void InstantiateProp(GameObject prefab)
    {
        if (prefab == null) return;

        GameObject newProp = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        
        newProp.transform.SetParent(currentIsland.transform);
        
        newProp.transform.position = Vector3.zero;
        Selection.activeGameObject = newProp;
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

        DrawPropLibrary();
    }
}

