using System;
using System.Collections.Generic;
using System.IO;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.SceneTemplate;
using UnityEngine;
using Object = UnityEngine.Object;

[System.Serializable]
public class MaterialColorGroup
{
    public string materialName;
    public Color color;
}

[System.Serializable]
public class TaggedMaterialData
{
    public string tag;
    public List<MaterialColorGroup> materials = new List<MaterialColorGroup>();
    public bool showMaterials = true;
}

/// <summary>
/// IslandPreviewWindow is an EditorWindow that allows users to preview and configure floating islands in the Unity Editor.
/// </summary>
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
    
    // Store custom colors: tag -> (materialName -> color)
    private Dictionary<string, Dictionary<string, Color>> customMaterialColors =
        new Dictionary<string, Dictionary<string, Color>>(StringComparer.OrdinalIgnoreCase);

    
    // Add a field at the class level to store foldout states (keys are stored in lower-case)
    private Dictionary<string, bool> foldoutStates = new Dictionary<string, bool>();
    private string islandName = "";

    private const string baseSavePath = "Assets/IslandEditor/Islands";
    private string TemplatePath = "Assets/IslandEditor/Template/CoreIslandEditorSceneTemplate.scenetemplate";
    private static string projectName = string.Empty;

    [Header("Island Top Settings")]
    [SerializeField]
    private string islandTopsFolderPath = "Assets/IslandEditor/IslandTops";
    private List<GameObject> islandTopPrefabs = new List<GameObject>();
    private int selectedIslandTopIndex = 0;

    [Header("Prop Settings")]
    [SerializeField]
    private string propsFolderPath = "Assets/IslandEditor/Props";

    [Header("Tag Color Settings")]
    [SerializeField]
    private Dictionary<string, Color> tagColors = new Dictionary<string, Color>();
    private Vector2 tagColorsScrollPos;
    private List<string> customTags = new List<string>();
    private List<string> defaultUnityTags = new List<string> 
    { 
        "Untagged", "Respawn", "Finish", "EditorOnly", "MainCamera",
        "Player", "GameController", "Water", "UI", "PostProcessing",
        "Island"
    };
    
    [Header("Material Colors")]
    [SerializeField]
    private List<TaggedMaterialData> taggedMaterials = new List<TaggedMaterialData>();
    private Vector2 materialScrollPos;
    
    [SerializeField]
    private Color islandTopColor = Color.white; // Default color


    private List<GameObject> propPrefabs = new List<GameObject>();
    private Vector2 propsScrollPos;
    private const int GRID_CELL_SIZE = 80;

    /// <summary>
    /// Initializes the IslandPreviewWindow by subscribing to the play mode state change event.
    /// </summary>
    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    /// <summary>
    /// Shows the Island Preview window in the Unity Editor.
    /// </summary>
    [MenuItem("Tools/Island Preview")]
    public static void ShowWindow()
    {
        var window = GetWindow<IslandPreviewWindow>("Island Preview");
        window.minSize = new Vector2(300, 300);
        window.Show();
    }
    private void OnEnable()
    {
        LoadIslandTopPrefabs();
        LoadPropPrefabs();
        RefreshCustomTags();
        selectedIslandTopIndex = EditorPrefs.GetInt("SelectedIslandTopIndex", 0);
        Debug.Log("OnEnable: Loaded selectedIslandTopIndex = " + selectedIslandTopIndex);
    }

    private void OnDisable()
    {
        currentIsland = null;
        EditorPrefs.SetInt("SelectedIslandTopIndex", selectedIslandTopIndex);
        Debug.Log("OnDisable: Saved selectedIslandTopIndex = " + selectedIslandTopIndex);
    }

    /// <summary>
    /// Handles play mode state changes to reset the island reference when returning to edit mode.
    /// </summary>
    /// <param name="state">The new play mode state.</param>
    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        var window = GetWindow<IslandPreviewWindow>();
        if (window != null)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                window.ResetIslandReference();
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                EditorPrefs.SetInt("SelectedIslandTopIndex", window.selectedIslandTopIndex);
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
private void RefreshCustomTags()
{
    taggedMaterials.Clear();
    List<GameObject> allGameObjects = new List<GameObject>();
    foreach (GameObject root in UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().GetRootGameObjects())
    {
        GetChildrenRecursive(root, allGameObjects);
    }

    // Collect tags (excluding default ones)
    HashSet<string> sceneTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach (GameObject go in allGameObjects)
    {
        if (go == null || !go.scene.IsValid() || !go.scene.isLoaded)
            continue;
        if (defaultUnityTags.Exists(d => d.Equals(go.tag, StringComparison.OrdinalIgnoreCase)))
            continue;
        sceneTags.Add(go.tag);
    }

    // Build tagged material data for each tag found
    foreach (var tag in sceneTags)
    {
        var objectsWithTag = allGameObjects.FindAll(go =>
            go != null && go.scene.IsValid() && go.scene.isLoaded &&
            string.Equals(go.tag, tag, StringComparison.OrdinalIgnoreCase)
        );

        if (objectsWithTag.Count == 0)
            continue;

        var materialData = new TaggedMaterialData { tag = tag };
        materialData.showMaterials = foldoutStates.TryGetValue(tag.ToLower(), out bool state) ? state : true;

        var uniqueMaterials = new Dictionary<string, MaterialColorGroup>(StringComparer.OrdinalIgnoreCase);
        foreach (var obj in objectsWithTag)
        {
            var renderers = obj.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in renderers)
            {
                foreach (var mat in renderer.sharedMaterials)
                {
                    if (mat == null)
                        continue;
                    string matName = mat.name.Replace(" (Instance)", "");
                    // Check if a custom color was already set
                    Color color = mat.color;
                    if (customMaterialColors.ContainsKey(tag) && customMaterialColors[tag].ContainsKey(matName))
                    {
                        color = customMaterialColors[tag][matName];
                    }
                    if (!uniqueMaterials.ContainsKey(matName))
                    {
                        uniqueMaterials[matName] = new MaterialColorGroup
                        {
                            materialName = matName,
                            color = color
                        };
                    }
                }
            }
        }
        if (uniqueMaterials.Count > 0)
        {
            materialData.materials.AddRange(uniqueMaterials.Values);
            taggedMaterials.Add(materialData);
        }
    }
}

    private void GetChildrenRecursive(GameObject obj, List<GameObject> list)
    {
        list.Add(obj);
        foreach (Transform child in obj.transform)
        {
            GetChildrenRecursive(child.gameObject, list);
        }
    }

// Add this method to apply material colors
    private void ApplyMaterialColors()
    {
        foreach (var tagData in taggedMaterials)
        {
            var objects = GameObject.FindGameObjectsWithTag(tagData.tag);
            foreach (var obj in objects)
            {
                var renderers = obj.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in renderers)
                {
                    var mats = renderer.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null)
                            continue;

                        string cleanName = mats[i].name.Replace(" (Instance)", "");
                        // Look up the desired color from our taggedMaterials (or fallback to the material's color)
                        Color desiredColor = tagData.materials.Find(m => m.materialName == cleanName)?.color ?? mats[i].color;
                        // Only update if the colors differ
                        if (mats[i].color != desiredColor)
                        {
                            Material newMat = new Material(mats[i]);
                            newMat.color = desiredColor;
                            mats[i] = newMat;
                        }
                    }
                    renderer.sharedMaterials = mats;
                }
            }
        }
    }



    /// <summary>
    /// Resets the current island reference and attempts to find the island in the scene.
    /// </summary>
    private void ResetIslandReference()
    {
        currentIsland = null;
        FindIslandInScene();

        if (currentIsland == null)
        {
            Debug.LogWarning("Island reference reset - load template scene if needed");
        }
    }

    /// <summary>
    /// Finds the island object in the current scene.
    /// </summary>
    private void FindIslandInScene()
    {
        var islands = FindObjectsByType<FloatingIslandGen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (islands.Length > 0)
        {
            currentIsland = islands[0];
            return;
        }

        GameObject islandGO = GameObject.FindGameObjectWithTag("Island");
        currentIsland = islandGO != null ? islandGO.GetComponent<FloatingIslandGen>() : null;

        if (currentIsland == null)
        {
            Debug.LogWarning("Island not found in any loaded scene. Load template scene first.");
        }
    }

    /// <summary>
    /// Updates the parameters of the current island.
    /// </summary>
    private void UpdateIslandParameters()
    {
        if (currentIsland == null || currentIsland.Equals(null))
        {
            FindIslandInScene();
            if (currentIsland == null)
            {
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
            return;
        }

        currentIsland.grassSegments = grassSegments;
        currentIsland.grassRadius = grassRadius;
        currentIsland.islandDepth = islandDepth;
        currentIsland.numBottomRings = numBottomRings;
        currentIsland.noiseFrequency = noiseFrequency;
        currentIsland.noiseAmplitude = noiseAmplitude;
        currentIsland.verticalNoiseAmplitude = verticalNoiseAmplitude;

        currentIsland.GenerateIsland();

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
                    //Debug.Log("Selected index 0");
                    break;
                case 1:
                    //Debug.Log("Selected index 1");
                    renderer = islandTop.gameObject.transform.Find("Plane").GetComponent<Renderer>();
                    //Debug.Log("Selected index 2");
                    break;
                case 2:
                    renderer = islandTop.gameObject.transform.Find("Plane").GetComponent<Renderer>();
                    //Debug.Log("Selected index 2");
                    break;
                case 3:
                    break;
                default:
                    currentIsland.islandTopPrefab = islandTopPrefabs[selectedIslandTopIndex];
                    break;
            }

            if (renderer != null)
            {
                Material mat = new Material(renderer.sharedMaterial);
                mat.color = islandTopColor;
                renderer.sharedMaterial = mat;
            }

            RefreshCustomTags();
            ApplyMaterialColors();

        }
    }

    /// <summary>
    /// Draws the GUI for the Island Preview window.
    /// </summary>
    private void OnGUI()
    {
        // Begin horizontal group for the island name textbox and create button
        EditorGUILayout.BeginHorizontal();

        // Island Name textbox (left)
        islandName = EditorGUILayout.TextField("Island Name", islandName, GUILayout.Width(250));

        // Disable the button if no island name is provided
        GUI.enabled = !string.IsNullOrEmpty(islandName);

        // Create new island button (right)
        if (GUILayout.Button("Create new island", GUILayout.Width(150)))
        {
            // Set the projectName (used for folder and scene naming) to the islandName entered
            projectName = islandName;

            // Check for duplicate scene names in the parent folder
            if (SceneExistsInFolder(baseSavePath, projectName))
            {
                // Display an error dialog if a scene with the same name already exists
                EditorUtility.DisplayDialog("Error", "A scene with the same name already exists.", "OK");
            }
            else
            {
                // Load the template asset and instantiate the scene using the island name
                SceneTemplateAsset template = AssetDatabase.LoadAssetAtPath<SceneTemplateAsset>(TemplatePath);
                InstantiateSceneTemplate(template);
                UpdateIslandParameters();
            }
        }

        // Restore GUI enabled state
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        EditorGUI.BeginChangeCheck();
        grassSegments = EditorGUILayout.IntSlider("Grass Segments", grassSegments, 4, 30);
        grassRadius = EditorGUILayout.Slider("Grass Radius", grassRadius, 50f, 60f);
        islandDepth = EditorGUILayout.Slider("Island Depth", islandDepth, 40f, 150f);
        numBottomRings = EditorGUILayout.IntSlider("Bottom Rings", numBottomRings, 3, 20);
        noiseFrequency = EditorGUILayout.Slider("Noise Frequency", noiseFrequency, 2f, 100f);
        noiseAmplitude = EditorGUILayout.Slider("Noise Amplitude", noiseAmplitude, 2f, 50f);
        verticalNoiseAmplitude = EditorGUILayout.Slider("Vertical Noise Amp", verticalNoiseAmplitude, 1f, 50f);

        GUILayout.Space(10);
        EditorGUILayout.LabelField("Island Top Prefab", EditorStyles.boldLabel);

        GUILayout.Space(10);
        if (islandTopPrefabs.Count > 0)
        {
            string[] options = islandTopPrefabs.ConvertAll(p => p.name).ToArray();

            if (currentIsland != null && currentIsland.islandTopPrefab != null)
            {
                int currentIndex = islandTopPrefabs.IndexOf(currentIsland.islandTopPrefab);
                selectedIslandTopIndex = currentIndex != -1 ? currentIndex : 0;
            }

            // Inside the OnGUI method where the dropdown is handled
            EditorGUI.BeginChangeCheck();
            selectedIslandTopIndex = EditorGUILayout.Popup("Select Prefab", selectedIslandTopIndex, options);
            if (EditorGUI.EndChangeCheck())
            {
                if (currentIsland != null)
                {
                    currentIsland.islandTopPrefab = islandTopPrefabs[selectedIslandTopIndex];
                    UpdateIslandParameters();
                    EditorUtility.SetDirty(currentIsland);
                    EditorSceneManager.MarkSceneDirty(currentIsland.gameObject.scene);
                }
                // Immediately save the selected index to EditorPrefs
                EditorPrefs.SetInt("SelectedIslandTopIndex", selectedIslandTopIndex);
                Debug.Log("Saved selectedIslandTopIndex: " + selectedIslandTopIndex);
            }

            // Add color picker for the selected island top prefab
            islandTopColor = EditorGUILayout.ColorField("Island Top Color", islandTopColor);
            if (EditorGUI.EndChangeCheck())
            {
                UpdateIslandParameters();
            }
        }
        else
        {
            EditorGUILayout.HelpBox("No island top prefabs found in folder.", MessageType.Info);
        }

        GUILayout.Space(20);
        EditorGUILayout.LabelField("Material Colors", EditorStyles.boldLabel);

        if (GUILayout.Button("Refresh Materials"))
        {
            RefreshCustomTags();
        }

        materialScrollPos = EditorGUILayout.BeginScrollView(materialScrollPos);

        foreach (var tagData in taggedMaterials)
        {
            // Draw a foldout header with a box style to visually group the color pickers.
            tagData.showMaterials = EditorGUILayout.Foldout(tagData.showMaterials, tagData.tag, true);
            // Store the state persistently using lower-case key.
            foldoutStates[tagData.tag.ToLower()] = tagData.showMaterials;

            if (tagData.showMaterials)
            {
                EditorGUILayout.BeginVertical("box");
                foreach (var materialGroup in tagData.materials)
                {
                    EditorGUI.BeginChangeCheck();
                    materialGroup.color = EditorGUILayout.ColorField(
                        new GUIContent(materialGroup.materialName),
                        materialGroup.color
                    );

                    if (EditorGUI.EndChangeCheck())
                    {
                        ApplyMaterialColors();
                        SceneView.RepaintAll();
                    }
                }

                EditorGUILayout.EndVertical();
            }
        }

        EditorGUILayout.EndScrollView();

        if (EditorGUI.EndChangeCheck())
        {
            UpdateIslandParameters();
        }

        DrawPropLibrary();
    }

    /// <summary>
    /// Delays the update of island parameters.
    /// </summary>
    /// <returns>An IEnumerator for the coroutine.</returns>
    private System.Collections.IEnumerator DelayedIslandUpdate()
    {
        yield return new WaitForSeconds(0.1f);
        UpdateIslandParameters();
    }
    
    private bool SceneExistsInFolder(string folderPath, string sceneName)
    {
        string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { folderPath });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string existingSceneName = Path.GetFileNameWithoutExtension(path);
            if (existingSceneName.Equals(sceneName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Instantiates a scene template and saves it to a unique folder.
    /// </summary>
    /// <param name="template">The scene template to instantiate.</param>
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
        string scenePath = Path.Combine(sceneFolder, $"{projectName}.unity");

        Debug.Log($"Instantiating scene template: {template.name}, Saving to: {scenePath}");

        var instantiatedScene = SceneTemplateService.Instantiate(template, false, null).scene;

        EditorSceneManager.SaveScene(instantiatedScene, scenePath);
        AssetDatabase.Refresh();

        AddSceneToBuildSettings(scenePath);
    }

    /// <summary>
    /// Creates a unique folder for the scene based on the project name.
    /// </summary>
    /// <param name="projectName">The project name to base the folder name on.</param>
    /// <returns>The path to the unique folder.</returns>
    private string CreateUniqueSceneFolder(string projectName)
    {
        EnsureBaseSavePathExists();

        string folderPath = Path.Combine(baseSavePath, projectName);
        int index = 1;
        string uniqueFolder = folderPath;

        while (Directory.Exists(uniqueFolder))
        {
            uniqueFolder = $"{folderPath}_{index:D3}";
            index++;
        }

        Directory.CreateDirectory(uniqueFolder);
        AssetDatabase.Refresh();

        return uniqueFolder;
    }

    /// <summary>
    /// Ensures that the base save path exists.
    /// </summary>
    private void EnsureBaseSavePathExists()
    {
        if (!Directory.Exists(baseSavePath))
        {
            Directory.CreateDirectory(baseSavePath);
            AssetDatabase.Refresh();
        }
    }

    /// <summary>
    /// Adds a scene to the build settings.
    /// </summary>
    /// <param name="scenePath">The path to the scene to add.</param>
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

    /// <summary>
    /// Loads prop prefabs from the specified folder.
    /// </summary>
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

    /// <summary>
    /// Draws the prop library in the GUI.
    /// </summary>
    private void DrawPropLibrary()
    {
        GUILayout.Space(20);
        GUILayout.Label("Prop Library", EditorStyles.boldLabel);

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

    /// <summary>
    /// Draws a button for a prop prefab in the GUI.
    /// </summary>
    /// <param name="prefab">The prop prefab to draw a button for.</param>
    private void DrawPropButton(GameObject prefab)
    {
        if (prefab == null) return;

        Texture2D preview = AssetPreview.GetAssetPreview(prefab) ??
                            AssetPreview.GetMiniThumbnail(prefab);

        GUILayout.BeginVertical(GUILayout.Width(GRID_CELL_SIZE));
        if (GUILayout.Button(preview, GUILayout.Width(GRID_CELL_SIZE),
                GUILayout.Height(GRID_CELL_SIZE)))
        {
            InstantiateProp(prefab);
        }

        Rect rect = GUILayoutUtility.GetLastRect();
        if (Event.current.type == EventType.MouseDrag && rect.Contains(Event.current.mousePosition))
        {
            DragAndDrop.PrepareStartDrag();
            DragAndDrop.objectReferences = new Object[] { prefab };
            DragAndDrop.StartDrag("Dragging Prop");
            Event.current.Use();
        }

        GUIStyle labelStyle = new GUIStyle(EditorStyles.miniLabel)
        {
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };
        EditorGUILayout.LabelField(prefab.name, labelStyle);
        GUILayout.EndVertical();
    }

    /// <summary>
    /// Instantiates a prop prefab in the scene.
    /// </summary>
    /// <param name="prefab">The prop prefab to instantiate.</param>
    private void InstantiateProp(GameObject prefab)
    {
        if (prefab == null) return;
        
        // If the prefab being instantiated has the "Portal" tag, check if one already exists.
        if (prefab.tag.Equals("Portal", StringComparison.OrdinalIgnoreCase))
        {
            GameObject existingPortal = GameObject.FindGameObjectWithTag("Portal");
            if (existingPortal != null)
            {
                EditorUtility.DisplayDialog("Portal Exists", "Only one Portal is allowed in the scene.", "OK");
                return;
            }
        }


        GameObject newProp = (GameObject)PrefabUtility.InstantiatePrefab(prefab);

        newProp.transform.SetParent(currentIsland.transform);

        newProp.transform.position = Vector3.zero;
        Selection.activeGameObject = newProp;
    }

    /// <summary>
    /// Loads island top prefabs from the specified folder.
    /// </summary>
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

        if (currentIsland != null && currentIsland.islandTopPrefab != null)
        {
            selectedIslandTopIndex = islandTopPrefabs.IndexOf(currentIsland.islandTopPrefab);
            if (selectedIslandTopIndex == -1) selectedIslandTopIndex = 0;
        }
    }
}