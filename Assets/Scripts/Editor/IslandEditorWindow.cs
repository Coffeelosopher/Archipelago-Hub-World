using System;
using System.Collections.Generic;
using System.IO;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.SceneTemplate;
using UnityEngine;
using Object = UnityEngine.Object;

public class IslandPreviewWindow : EditorWindow
{
    public FloatingIslandGen currentIsland;
    private int grassSegments = 35;
    private float grassRadius = 55f;
    private float islandDepth = 60f;
    private int numBottomRings = 8;
    private float noiseFrequency = 26f;
    private float noiseAmplitude = 26f;
    private float verticalNoiseAmplitude = 5f;
    
    private const string baseSavePath = "Assets/IslandEditor/Islands";
    private string TemplatePath = "Assets/IslandEditor/Template/CoreIslandEditorSceneTemplate.scenetemplate";
    private static string projectName = string.Empty;
    
    [Header("Island Top Settings")]
    [SerializeField]
    private string islandTopsFolderPath = "Assets/IslandEditor/IslandTops";
    private List<GameObject> islandTopPrefabs = new List<GameObject>();
    private int selectedIslandTopIndex = 0;

    [Header("Prop Settings")] [SerializeField]
    private string propsFolderPath = "Assets/IslandEditor/Props";
    
    [Header("Color Settings")]
    [SerializeField]
    private Color islandTopColor = Color.white;

    private List<GameObject> propPrefabs = new List<GameObject>();
    private Vector2 propsScrollPos;
    private const int GRID_CELL_SIZE = 80;

    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    [MenuItem("Tools/Island Preview")]
    public static void ShowWindow()
    {
        var window = GetWindow<IslandPreviewWindow>("Island Preview");
        window.minSize = new Vector2(300, 300);
        window.Show();
    }

    private void OnDisable()
    {
        currentIsland = null;
    }
    
    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            // Reset island reference when returning to edit mode
            var window = GetWindow<IslandPreviewWindow>();
            if (window != null)
            {
                window.ResetIslandReference();
            }
        }
    }

    private void ResetIslandReference()
    {
        currentIsland = null;
        FindIslandInScene();
        
        // Additional check if we need to force reload the template
        if (currentIsland == null)
        {
            Debug.LogWarning("Island reference reset - load template scene if needed");
        }
    }

    private void FindIslandInScene()
    {
        // More robust search that handles cross-scene references
        var islands = FindObjectsByType<FloatingIslandGen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (islands.Length > 0)
        {
            currentIsland = islands[0];
            return;
        }

        // Fallback to tag search
        GameObject islandGO = GameObject.FindGameObjectWithTag("Island");
        currentIsland = islandGO != null ? islandGO.GetComponent<FloatingIslandGen>() : null;

        if (currentIsland == null)
        {
            Debug.LogWarning("Island not found in any loaded scene. Load template scene first.");
        }
    }


    private void UpdateIslandParameters()
    {
        // Look for the island object by its tag in the loaded scene template
        if (currentIsland == null || currentIsland.Equals(null))
        {
            FindIslandInScene();
            if (currentIsland == null)
            {
                Debug.LogError("No island found to update!");
                return;
            }
            GameObject islandGO = GameObject.FindGameObjectWithTag("Island");
            if (islandGO != null)
            {
                currentIsland = islandGO.GetComponent<FloatingIslandGen>();
            }
        }

        if (currentIsland == null)
        {
            Debug.LogError("No island found to update!");
            return;
        }

        // Update island parameters
        currentIsland.grassSegments = grassSegments;
        currentIsland.grassRadius = grassRadius;
        currentIsland.islandDepth = islandDepth;
        currentIsland.numBottomRings = numBottomRings;
        currentIsland.noiseFrequency = noiseFrequency;
        currentIsland.noiseAmplitude = noiseAmplitude;
        currentIsland.verticalNoiseAmplitude = verticalNoiseAmplitude;

        currentIsland.GenerateIsland();

        // Ensure only one island top exists by removing duplicates
        Transform[] islandTops = currentIsland.GetComponentsInChildren<Transform>(true);
        List<Transform> topList = new List<Transform>();

        foreach (Transform t in islandTops)
        {
            if (t.name == "IslandTop")
            {
                topList.Add(t);
            }
        }
        while (topList.Count > 1)
        {
            DestroyImmediate(topList[1].gameObject);
            topList.RemoveAt(1);
        }
        
        // Update island top color
        Transform islandTop = currentIsland.transform.Find("IslandTop");
        if (islandTop == null)
        {
            islandTop = currentIsland.transform.Find("Plane");
        }
        if (islandTop != null)
        {
            Renderer renderer = islandTop.GetChild(0).GetComponent<Renderer>();
            switch (selectedIslandTopIndex)
            {
                case 0:
                    Debug.Log("Selected index 0");
                    break;
                case 1:
                    Debug.Log("Selected index 1");
                    renderer = islandTop.gameObject.transform.Find("Plane").GetComponent<Renderer>();    Debug.Log("Selected index 2");
                    break;
                case 2:
                    // For the island_top_green prefab, change the color of the plane
                    renderer = islandTop.gameObject.transform.Find("Plane").GetComponent<Renderer>();    Debug.Log("Selected index 2");
                    break;
                case 3:
                    // For the island_top_winter prefab, change the color of the house
                    // already the first child of the prefab
                    break;
                default:
                    currentIsland.islandTopPrefab = islandTopPrefabs[selectedIslandTopIndex];
                    break;
                
            }
            if (renderer != null)
            {
                // Create a new material instance to preserve original material
                Material mat = new Material(renderer.sharedMaterial);
                mat.color = islandTopColor;
                renderer.sharedMaterial = mat;
            }
        }
    }

    private void OnGUI()
    {
        
        if (GUILayout.Button("Load Template Scene"))
        {
            // Load the template scene that already contains the island, player and light
            SceneTemplateAsset template = AssetDatabase.LoadAssetAtPath<SceneTemplateAsset>(TemplatePath);
           InstantiateSceneTemplate(template);
           UpdateIslandParameters();
        }

        // Provide controls to adjust island parameters
        EditorGUI.BeginChangeCheck();
        grassSegments = EditorGUILayout.IntSlider("Grass Segments", grassSegments, 4, 30);
        grassRadius = EditorGUILayout.Slider("Grass Radius", grassRadius, 50f, 60f);
        islandDepth = EditorGUILayout.Slider("Island Depth", islandDepth, 40f, 150f);
        numBottomRings = EditorGUILayout.IntSlider("Bottom Rings", numBottomRings, 3, 20);
        noiseFrequency = EditorGUILayout.Slider("Noise Frequency", noiseFrequency, 2f, 100f);
        noiseAmplitude = EditorGUILayout.Slider("Noise Amplitude", noiseAmplitude, 2f, 50f);
        verticalNoiseAmplitude = EditorGUILayout.Slider("Vertical Noise Amp", verticalNoiseAmplitude, 1f, 10f);
        
        // Island Top Prefab Dropdown
        GUILayout.Space(10);
        EditorGUILayout.LabelField("Island Top Prefab", EditorStyles.boldLabel);

        GUILayout.Space(10);
        if (islandTopPrefabs.Count > 0)
        {
            string[] options = islandTopPrefabs.ConvertAll(p => p.name).ToArray();
            
            // Check current prefab and update index
            if (currentIsland != null && currentIsland.islandTopPrefab != null)
            {
                int currentIndex = islandTopPrefabs.IndexOf(currentIsland.islandTopPrefab);
                selectedIslandTopIndex = currentIndex != -1 ? currentIndex : 0;
            }

            EditorGUI.BeginChangeCheck();
            selectedIslandTopIndex = EditorGUILayout.Popup("Select Prefab", selectedIslandTopIndex, options);
            if (EditorGUI.EndChangeCheck() && currentIsland != null)
            {
                currentIsland.islandTopPrefab = islandTopPrefabs[selectedIslandTopIndex];
                UpdateIslandParameters();
            }
        }
        else
        {
            EditorGUILayout.HelpBox("No island top prefabs found in folder.", MessageType.Info);
        }
        
        
        islandTopColor = EditorGUILayout.ColorField("Island Top Color", islandTopColor);

        if (EditorGUI.EndChangeCheck())
        {
            UpdateIslandParameters();
        }
        
        DrawPropLibrary();
    }

    private System.Collections.IEnumerator DelayedIslandUpdate()
    {
        yield return new WaitForSeconds(0.1f);
        UpdateIslandParameters();
    }
    
    private void InstantiateSceneTemplate(SceneTemplateAsset template)
    {
        if (template == null)
        {
            Debug.LogError("Scene template is null!");
            return;
        }
        if (Application.isPlaying)
        {
            Debug.LogWarning("Cannot create a new scene while the game is running.");
            return;
        }

        string sceneFolder = CreateUniqueSceneFolder(projectName);
        string scenePath = Path.Combine(sceneFolder, $"{projectName}.unity");  // Use projectName as scene name

        Debug.Log($"Instantiating scene template: {template.name}, Saving to: {scenePath}");

        var instantiatedScene = SceneTemplateService.Instantiate(template, false, null).scene;

        // Save the scene inside its dedicated folder
        EditorSceneManager.SaveScene(instantiatedScene, scenePath);
        AssetDatabase.Refresh();

        // Add the scene to the build settings
        AddSceneToBuildSettings(scenePath);
    }
    
    private string CreateUniqueSceneFolder(string projectName)
    {
        EnsureBaseSavePathExists();

        string folderPath = Path.Combine(baseSavePath, projectName);
        int index = 1;
        string uniqueFolder = folderPath;

        // Ensure unique folder name
        while (Directory.Exists(uniqueFolder))
        {
            uniqueFolder = $"{folderPath}_{index:D3}";
            index++;
        }

        Directory.CreateDirectory(uniqueFolder);
        AssetDatabase.Refresh();

        return uniqueFolder;
    }
    
    private void EnsureBaseSavePathExists()
    {
        if (!Directory.Exists(baseSavePath))
        {
            Directory.CreateDirectory(baseSavePath);
            AssetDatabase.Refresh();
        }
    }
    
    private void AddSceneToBuildSettings(string scenePath)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(scene => scene.path == scenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"Added {scenePath} to build settings.");
        }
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
    
    private void LoadIslandTopPrefabs()
    {
        islandTopPrefabs.Clear();
        if (!AssetDatabase.IsValidFolder(islandTopsFolderPath))
        {
            Debug.LogError("Invalid island tops folder path!");
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { islandTopsFolderPath });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                islandTopPrefabs.Add(prefab);
            }
        }

        // Sync selection with current island's prefab
        if (currentIsland != null && currentIsland.islandTopPrefab != null)
        {
            selectedIslandTopIndex = islandTopPrefabs.IndexOf(currentIsland.islandTopPrefab);
            if (selectedIslandTopIndex == -1) selectedIslandTopIndex = 0;
        }
    }


}