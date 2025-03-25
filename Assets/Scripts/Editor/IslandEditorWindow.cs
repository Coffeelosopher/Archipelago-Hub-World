using System;
using System.Collections.Generic;
using System.IO;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.SceneTemplate;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// A simple grouping of a material's name and its assigned color.
/// </summary>
[System.Serializable]
public class MaterialColorGroup
{
    /// <summary>
    /// The name of the material.
    /// </summary>
    public string materialName;
    
    /// <summary>
    /// The color associated with the material.
    /// </summary>
    public Color color;
}

/// <summary>
/// Holds a tag and a list of materials (with colors) associated with that tag.
/// </summary>
[System.Serializable]
public class TaggedMaterialData
{
    /// <summary>
    /// The tag associated with the materials.
    /// </summary>
    public string tag;
    
    /// <summary>
    /// List of materials and their colors for this tag.
    /// </summary>
    public List<MaterialColorGroup> materials = new List<MaterialColorGroup>();
    
    /// <summary>
    /// Determines if the materials for this tag should be shown in the GUI.
    /// </summary>
    public bool showMaterials = true;
}

/// <summary>
/// IslandPreviewWindow is an EditorWindow that allows users to preview and configure floating islands in the Unity Editor.
/// </summary>
public class IslandPreviewWindow : EditorWindow
{
    /// <summary>
    /// Reference to the current floating island generator instance.
    /// </summary>
    public FloatingIslandGen currentIsland;

    // Island generation parameters.
    private int grassSegments = 35;
    private float grassRadius = 55f;
    private float islandDepth = 60f;
    private int numBottomRings = 8;
    private float noiseFrequency = 26f;
    private float noiseAmplitude = 26f;
    private float verticalNoiseAmplitude = 5f;
    
    /// <summary>
    /// Custom material colors per tag. Each tag maps to a dictionary mapping material names to colors.
    /// </summary>
    private Dictionary<string, Dictionary<string, Color>> customMaterialColors =
        new Dictionary<string, Dictionary<string, Color>>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Persistent foldout state for each tag in lower-case.
    /// </summary>
    private Dictionary<string, bool> foldoutStates = new Dictionary<string, bool>();

    /// <summary>
    /// Name of the island (used for scene naming and folder creation).
    /// </summary>
    private string islandName = "";

    /// <summary>
    /// Base path where new island scenes are saved.
    /// </summary>
    private const string baseSavePath = "Assets/IslandEditor/Islands";

    /// <summary>
    /// Path to the scene template asset.
    /// </summary>
    public string TemplatePath = "Assets/IslandEditor/Template/CoreIslandEditorSceneTemplate.scenetemplate";

    /// <summary>
    /// Cached project name used for scene naming.
    /// </summary>
    public string projectName = string.Empty;

    #region Island Top Settings

    [Header("Island Top Settings")]
    [SerializeField]
    private string islandTopsFolderPath = "Assets/IslandEditor/IslandTops";
    private List<GameObject> islandTopPrefabs = new List<GameObject>();
    private int selectedIslandTopIndex = 0;

    #endregion

    #region Prop Settings

    [Header("Prop Settings")]
    [SerializeField]
    private string propsFolderPath = "Assets/IslandEditor/Props";
    private List<GameObject> propPrefabs = new List<GameObject>();
    private Vector2 propsScrollPos;
    private const int GRID_CELL_SIZE = 80;

    #endregion

    #region Tag Color Settings

    [Header("Tag Color Settings")]
    [SerializeField]
    private Dictionary<string, Color> tagColors = new Dictionary<string, Color>();
    private Vector2 tagColorsScrollPos;
    private List<string> customTags = new List<string>();

    /// <summary>
    /// A list of default Unity tags to ignore when collecting custom tags.
    /// </summary>
    private List<string> defaultUnityTags = new List<string> 
    { 
        "Untagged", "Respawn", "Finish", "EditorOnly", "MainCamera",
        "Player", "GameController", "Water", "UI", "PostProcessing",
        "userIsland"
    };

    #endregion

    #region Material Colors

    [Header("Material Colors")]
    [SerializeField]
    private List<TaggedMaterialData> taggedMaterials = new List<TaggedMaterialData>();
    private Vector2 materialScrollPos;
    
    /// <summary>
    /// The color applied to the island top. Default is white.
    /// </summary>
    [SerializeField]
    private Color islandTopColor = Color.white; 

    #endregion

    #region Initialization

    /// <summary>
    /// Initializes the IslandPreviewWindow by subscribing to the play mode state change event.
    /// </summary>
    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        //EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    /// <summary>
    /// Opens the Island Preview window from the Tools menu.
    /// </summary>
    [MenuItem("Tools/Island Preview")]
    public static void ShowWindow()
    {
        var window = GetWindow<IslandPreviewWindow>("Island Preview");
        window.minSize = new Vector2(300, 300);
        window.Show();
    }

    /// <summary>
    /// Called when the window is enabled. Loads prefabs and restores settings.
    /// </summary>
    private void OnEnable()
    {
        LoadIslandTopPrefabs();
        LoadPropPrefabs();
        RefreshCustomTags();
        selectedIslandTopIndex = EditorPrefs.GetInt("SelectedIslandTopIndex", 0);
        LoadCurrentIslandParameters();
        Debug.Log("OnEnable: Loaded selectedIslandTopIndex = " + selectedIslandTopIndex);
    }
    
    
    /// <summary>
    /// Loads the current island parameters into the editor window.
    /// </summary>
    private void LoadCurrentIslandParameters()
    {
        if (currentIsland == null)
        {
            FindIslandInScene();
        }

        if (currentIsland != null)
        {
            grassSegments = currentIsland.grassSegments;
            grassRadius = currentIsland.grassRadius;
            islandDepth = currentIsland.islandDepth;
            numBottomRings = currentIsland.numBottomRings;
            noiseFrequency = currentIsland.noiseFrequency;
            noiseAmplitude = currentIsland.noiseAmplitude;
            verticalNoiseAmplitude = currentIsland.verticalNoiseAmplitude;
            // get island color, its the first child of the island top, which is the first child of the island
            islandTopColor = currentIsland.transform.GetChild(0).GetChild(0).GetComponent<Renderer>().sharedMaterial.color;
        }
    }

    /// <summary>
    /// Called when the window is disabled. Saves settings and clears the island reference.
    /// </summary>
    private void OnDisable()
    {
        currentIsland = null;
        EditorPrefs.SetInt("SelectedIslandTopIndex", selectedIslandTopIndex);
        Debug.Log("OnDisable: Saved selectedIslandTopIndex = " + selectedIslandTopIndex);
    }

    /// <summary>
    /// Handles play mode state changes to reset or save settings when entering or exiting play mode.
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

    #endregion

    #region Tag and Material Management

    /// <summary>
    /// Refreshes the list of custom tags and associated material data found in the active scene.
    /// </summary>
    private void RefreshCustomTags()
    {
        taggedMaterials.Clear();
        List<GameObject> allGameObjects = new List<GameObject>();

        // Get all root objects from the active scene.
        foreach (GameObject root in UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            GetChildrenRecursive(root, allGameObjects);
        }

        // Collect custom tags, excluding default Unity tags.
        HashSet<string> sceneTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (GameObject go in allGameObjects)
        {
            if (go == null || !go.scene.IsValid() || !go.scene.isLoaded)
                continue;
            if (defaultUnityTags.Exists(d => d.Equals(go.tag, StringComparison.OrdinalIgnoreCase)))
                continue;
            sceneTags.Add(go.tag);
        }

        // For each found tag, collect material data.
        foreach (var tag in sceneTags)
        {
            var objectsWithTag = allGameObjects.FindAll(go =>
                go != null && go.scene.IsValid() && go.scene.isLoaded &&
                string.Equals(go.tag, tag, StringComparison.OrdinalIgnoreCase)
            );

            if (objectsWithTag.Count == 0)
                continue;

            var materialData = new TaggedMaterialData { tag = tag };
            // Retrieve saved foldout state if available.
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
                        // Retrieve any custom color if it was already set.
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

    /// <summary>
    /// Recursively collects all children of a GameObject.
    /// </summary>
    /// <param name="obj">The GameObject to traverse.</param>
    /// <param name="list">The list to add child objects to.</param>
    private void GetChildrenRecursive(GameObject obj, List<GameObject> list)
    {
        list.Add(obj);
        foreach (Transform child in obj.transform)
        {
            GetChildrenRecursive(child.gameObject, list);
        }
    }

    /// <summary>
    /// Applies the custom material colors to all objects in the scene based on their tags.
    /// </summary>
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
                        // Look up the desired color; fallback to the material's own color if not found.
                        Color desiredColor = tagData.materials.Find(m => m.materialName == cleanName)?.color ?? mats[i].color;
                        // Only update if the color is different.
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

    #endregion

    #region Island Management

    
    
    /// <summary>
    /// Resets the current island reference and attempts to locate the island in the scene.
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
    /// Searches for a FloatingIslandGen instance in the scene.
    /// </summary>
    private void FindIslandInScene()
    {
        var islands = FindObjectsByType<FloatingIslandGen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (islands.Length > 0)
        {
            currentIsland = islands[0];
            return;
        }

        GameObject islandGO = GameObject.FindGameObjectWithTag("userIsland");
        currentIsland = islandGO != null ? islandGO.GetComponent<FloatingIslandGen>() : null;

        if (currentIsland == null)
        {
            Debug.LogWarning("Island not found in any loaded scene. Load template scene first.");
        }
    }

    /// <summary>
    /// Updates island parameters and regenerates the island. Also updates island top prefab and applies colors.
    /// </summary>
    public void UpdateIslandParameters()
    {
        // If the island reference is missing or destroyed, attempt to find it again.
        if (currentIsland == null || currentIsland.Equals(null))
        {
            FindIslandInScene();
            if (currentIsland == null)
            {
                return;
            }

            GameObject islandGO = GameObject.FindGameObjectWithTag("userIsland");
            if (islandGO != null)
            {
                currentIsland = islandGO.GetComponent<FloatingIslandGen>();
            }
        }

        if (currentIsland == null)
        {
            return;
        }

        // Update island generation parameters.
        currentIsland.grassSegments = grassSegments;
        currentIsland.grassRadius = grassRadius;
        currentIsland.islandDepth = islandDepth;
        currentIsland.numBottomRings = numBottomRings;
        currentIsland.noiseFrequency = noiseFrequency;
        currentIsland.noiseAmplitude = noiseAmplitude;
        currentIsland.verticalNoiseAmplitude = verticalNoiseAmplitude;

        // Generate the island.
        currentIsland.GenerateIsland();

        // Find and manage island top objects.
        Transform[] islandTops = currentIsland.GetComponentsInChildren<Transform>(true);
        List<Transform> topList = new List<Transform>();

        foreach (Transform t in islandTops)
        {
            if (t.name == "IslandTop")
            {
                topList.Add(t);
            }
        }

        // Remove duplicate island top objects.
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
            // Determine the renderer to update based on the selected island top prefab.
            Renderer renderer = islandTop.GetChild(0).GetComponent<Renderer>();
            switch (selectedIslandTopIndex)
            {
                case 0:
                    // Use default renderer.
                    break;
                case 1:
                    renderer = islandTop.gameObject.transform.Find("Plane").GetComponent<Renderer>();
                    break;
                case 2:
                    renderer = islandTop.gameObject.transform.Find("Plane").GetComponent<Renderer>();
                    break;
                case 3:
                    break;
                default:
                    currentIsland.islandTopPrefab = islandTopPrefabs[selectedIslandTopIndex];
                    break;
            }

            // Update the material color for the island top.
            if (renderer != null)
            {
                Material mat = new Material(renderer.sharedMaterial);
                mat.color = islandTopColor;
                renderer.sharedMaterial = mat;
            }

            // Refresh materials and apply any custom colors.
            RefreshCustomTags();
            ApplyMaterialColors();
            
            // Mark the scene as dirty to save changes.
            EditorUtility.SetDirty(currentIsland);
            EditorSceneManager.MarkSceneDirty(currentIsland.gameObject.scene);
        }
    }

    #endregion

    #region GUI and Scene Template Management

    /// <summary>
    /// Renders the GUI for the Island Preview window.
    /// </summary>
    private void OnGUI()
    {
        // Begin a horizontal group for the island name input and create button.
        EditorGUILayout.BeginHorizontal();

  

        // Reset GUI.enabled.
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        EditorGUI.BeginChangeCheck();

        // Display sliders for island generation parameters.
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

        // Handle island top prefab selection.
        if (islandTopPrefabs.Count > 0)
        {
            string[] options = islandTopPrefabs.ConvertAll(p => p.name).ToArray();

            if (currentIsland != null && currentIsland.islandTopPrefab != null)
            {
                int currentIndex = islandTopPrefabs.IndexOf(currentIsland.islandTopPrefab);
                selectedIslandTopIndex = currentIndex != -1 ? currentIndex : 0;
            }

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
                // Save the selected index.
                EditorPrefs.SetInt("SelectedIslandTopIndex", selectedIslandTopIndex);
                Debug.Log("Saved selectedIslandTopIndex: " + selectedIslandTopIndex);
            }

            // Island top color picker.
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

        // Button to refresh the materials list.
        if (GUILayout.Button("Refresh Materials"))
        {
            RefreshCustomTags();
        }

        // Scroll view for material colors.
        materialScrollPos = EditorGUILayout.BeginScrollView(materialScrollPos);
        foreach (var tagData in taggedMaterials)
        {
            // Draw foldout for each tag.
            tagData.showMaterials = EditorGUILayout.Foldout(tagData.showMaterials, tagData.tag, true);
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

        // Draw the prop library section.
        DrawPropLibrary();
    }
    
    
    
      /// <summary>
    /// Callback invoked by the scene selector window when a scene is selected.
    /// </summary>
    /// <param name="selectedScenePath">The path of the scene that was clicked.</param>
    public void OnSceneSelectedCallback(string selectedScenePath)
    {
        // Get the folder where the selected scene resides.
        string sceneDirectory = Path.GetDirectoryName(selectedScenePath);
        // Define the target Island folder (a subfolder named "Island" inside that directory).
        string islandFolder = Path.Combine(sceneDirectory, "Island");

        // If the Island folder exists, try to find an island scene inside it.
        if (Directory.Exists(islandFolder))
        {
            string[] unityFiles = Directory.GetFiles(islandFolder, "*.unity", SearchOption.TopDirectoryOnly);
            if (unityFiles.Length > 0)
            {
                // Open the first found island scene.
                EditorSceneManager.OpenScene(unityFiles[0]);
                return;
            }
        }
        else
        {
            // Create the Island folder if it doesn't exist.
            Directory.CreateDirectory(islandFolder);
            AssetDatabase.Refresh();
        }

        // Derive the new island name from the selected level scene.
        string levelSceneName = Path.GetFileNameWithoutExtension(selectedScenePath);
        string baseName = levelSceneName + "_Island";
        string uniqueIslandName = GenerateUniqueIslandName(islandFolder, baseName);
        string newScenePath = Path.Combine(islandFolder, uniqueIslandName + ".unity");

        // Load the scene template asset.
        SceneTemplateAsset template = AssetDatabase.LoadAssetAtPath<SceneTemplateAsset>(TemplatePath);
        if (template == null)
        {
            Debug.LogError("Scene template is null!");
            return;
        }

        Debug.Log($"Instantiating scene template: {template.name}, Saving to: {newScenePath}");

        // Instantiate the scene template.
        var instantiatedScene = SceneTemplateService.Instantiate(template, false, null).scene;
        EditorSceneManager.SaveScene(instantiatedScene, newScenePath);
        AssetDatabase.Refresh();
        AddSceneToBuildSettings(newScenePath);

        // Update island parameters as needed.
        UpdateIslandParameters();
    }

    /// <summary>
    /// Generates a unique island name within the specified folder.
    /// </summary>
    /// <param name="islandFolder">The folder in which the island scene will be saved.</param>
    /// <returns>A unique island name.</returns>
    private string GenerateUniqueIslandName(string islandFolder, string baseName)
    {
        string uniqueName = baseName;
        int counter = 1;
        string potentialPath = Path.Combine(islandFolder, uniqueName + ".unity");
        while (File.Exists(potentialPath))
        {
            uniqueName = baseName + "_" + counter.ToString("D3");
            potentialPath = Path.Combine(islandFolder, uniqueName + ".unity");
            counter++;
        }
        return uniqueName;
    }

    /// <summary>
    /// Delays the update of island parameters.
    /// </summary>
    /// <returns>An IEnumerator for use in a coroutine.</returns>
    private System.Collections.IEnumerator DelayedIslandUpdate()
    {
        yield return new WaitForSeconds(0.1f);
        UpdateIslandParameters();
    }
    
    /// <summary>
    /// Checks if a scene with a given name exists in a specified folder.
    /// </summary>
    /// <param name="folderPath">The folder path to search.</param>
    /// <param name="sceneName">The name of the scene to check for.</param>
    /// <returns>True if the scene exists; otherwise, false.</returns>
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
    /// Instantiates a scene from a template and saves it to a uniquely named folder.
    /// </summary>
    /// <param name="template">The scene template asset.</param>
    public void InstantiateSceneTemplate(SceneTemplateAsset template)
    {
        //template = AssetDatabase.LoadAssetAtPath<SceneTemplateAsset>(TemplatePath);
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
    /// Creates a unique folder for a new scene based on the project name.
    /// </summary>
    /// <param name="projectName">The base project name.</param>
    /// <returns>The path of the newly created unique folder.</returns>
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
    /// Ensures that the base folder for saving scenes exists.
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
    /// Adds a newly created scene to the project's build settings.
    /// </summary>
    /// <param name="scenePath">The file path of the scene.</param>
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

    #endregion

    #region Prop Library Management

    /// <summary>
    /// Loads prop prefabs from the designated props folder.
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
    /// Draws the prop library GUI section, displaying a grid of available prop prefabs.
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
    /// Draws an individual button for a prop prefab with its preview image and name.
    /// </summary>
    /// <param name="prefab">The prop prefab to display.</param>
    private void DrawPropButton(GameObject prefab)
    {
        if (prefab == null) return;

        // Retrieve a preview texture for the prefab.
        Texture2D preview = AssetPreview.GetAssetPreview(prefab) ??
                            AssetPreview.GetMiniThumbnail(prefab);

        GUILayout.BeginVertical(GUILayout.Width(GRID_CELL_SIZE));
        if (GUILayout.Button(preview, GUILayout.Width(GRID_CELL_SIZE), GUILayout.Height(GRID_CELL_SIZE)))
        {
            InstantiateProp(prefab);
        }

        // Enable drag-and-drop for the prefab.
        Rect rect = GUILayoutUtility.GetLastRect();
        if (Event.current.type == EventType.MouseDrag && rect.Contains(Event.current.mousePosition))
        {
            DragAndDrop.PrepareStartDrag();
            DragAndDrop.objectReferences = new Object[] { prefab };
            DragAndDrop.StartDrag("Dragging Prop");
            Event.current.Use();
        }

        // Display the prefab name.
        GUIStyle labelStyle = new GUIStyle(EditorStyles.miniLabel)
        {
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };
        EditorGUILayout.LabelField(prefab.name, labelStyle);
        GUILayout.EndVertical();
    }

    /// <summary>
    /// Instantiates a selected prop prefab into the scene, ensuring only one Portal exists.
    /// </summary>
    /// <param name="prefab">The prop prefab to instantiate.</param>
    private void InstantiateProp(GameObject prefab)
    {
        if (prefab == null) return;
        
        // If the prefab is tagged as "Portal", ensure only one instance exists.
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

    #endregion

    #region Island Top Prefab Management

    /// <summary>
    /// Loads island top prefabs from the designated folder.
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

        // Update the selected index based on the current island top prefab.
        if (currentIsland != null && currentIsland.islandTopPrefab != null)
        {
            selectedIslandTopIndex = islandTopPrefabs.IndexOf(currentIsland.islandTopPrefab);
            if (selectedIslandTopIndex == -1) selectedIslandTopIndex = 0;
        }
    }

    #endregion
}
