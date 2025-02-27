using UnityEditor;
using UnityEditor.SceneTemplate;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using Global;

/// <summary>
/// LevelCreatorWindow is an EditorWindow that allows users to create new game levels
/// using predefined scene templates.
/// </summary>
public class LevelCreatorWindow : EditorWindow
{
    /// <summary>
    /// Contains all scene templates that can be used to create new levels.
    /// </summary>
    private static List<SceneTemplateAsset> sceneTemplates = new List<SceneTemplateAsset>();
    
    private const string baseSavePath = "Assets/Scenes/";
    private static string projectName = string.Empty;

    /// <summary>
    /// Shows the Level Creator window when 'Level Creator' is selected from the Tools menu.
    /// </summary>
    [MenuItem("Tools/Level Creator")]
    public static void ShowWindow()
    {
        DockWindow();
    }

    /// <summary>
    /// Shows the Level Creator window on load.
    /// </summary>
    private static void ShowWindowOnLoad()
    {
        DockWindow();
    }

    /// <summary>
    /// Docks the Level Creator window next to the Inspector window.
    /// </summary>
    private static void DockWindow()
    {
        Type inspectorType = Type.GetType("UnityEditor.InspectorWindow,UnityEditor.dll");

        if (inspectorType != null)
        {
            var window = GetWindow<LevelCreatorWindow>("Level Creator", true, inspectorType);
            window.titleContent = new GUIContent("Level Creator");
        }
        else
        {
            Debug.LogError("InspectorWindow type not found!");
            GetWindow<LevelCreatorWindow>("Level Creator");
        }
    }
    
    private void OnEnable()
    {
        LoadSceneTemplates();
    }

    /// <summary>
    /// Loads all scene templates from the specified directory.
    /// </summary>
    private static void LoadSceneTemplates()
    {
        sceneTemplates.Clear();
        string[] guids = AssetDatabase.FindAssets("t:SceneTemplateAsset", new[] { "Assets/CoreLevels" });

        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            SceneTemplateAsset template = AssetDatabase.LoadAssetAtPath<SceneTemplateAsset>(assetPath);
            if (template != null)
            {
                sceneTemplates.Add(template);
            }
        }
    }

    /// <summary>
    /// Draws the GUI for the Level Creator window.
    /// </summary>
    private void OnGUI()
    {
        GUILayout.Label("Create New Game", EditorStyles.boldLabel);

        // Show project name input field
        GUILayout.Label("Enter Project Name", EditorStyles.label);
        projectName = EditorGUILayout.TextField("Project Name", projectName);

        // Display buttons for each scene template
        float buttonWidth = position.width * 0.9f;

        foreach (SceneTemplateAsset template in sceneTemplates)
        {
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button($"Create {template.name} Game", GUILayout.Width(buttonWidth), GUILayout.Height(50)))
            {
                if (!string.IsNullOrEmpty(projectName))
                {
                    InstantiateSceneTemplate(template);
                }
                else
                {
                    EditorUtility.DisplayDialog("Error", "Please enter a project name before creating the scene.", "OK");
                }
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
        }

        // Add 'back to hub' button
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Back to Hub", GUILayout.Width(buttonWidth), GUILayout.Height(50)))
        {
            SaveAndLoadSampleScene();
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }
    
    /// <summary>
    /// Saves the current scene and loads the SampleScene.
    /// </summary>
    private void SaveAndLoadSampleScene()
    {
        // Save the current scene
        EditorSceneManager.SaveOpenScenes();

        // Load the SampleScene
        EditorSceneManager.OpenScene(Manager.mainHubPath, OpenSceneMode.Single);
        //EditorSceneManager.OpenScene("Assets/UI/Menu/Scenes/MenuScene", OpenSceneMode.Additive);
    }

    /// <summary>
    /// Instantiates a new scene from the given template and saves it.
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
        string scenePath = Path.Combine(sceneFolder, $"{projectName}.unity");  // Use projectName as scene name

        Debug.Log($"Instantiating scene template: {template.name}, Saving to: {scenePath}");

        var instantiatedScene = SceneTemplateService.Instantiate(template, false, null).scene;

        // Save the scene inside its dedicated folder
        EditorSceneManager.SaveScene(instantiatedScene, scenePath);
        AssetDatabase.Refresh();

        // Add the scene to the build settings
        AddSceneToBuildSettings(scenePath);
    }

    /// <summary>
    /// Adds the specified scene to the build settings.
    /// </summary>
    /// <param name="scenePath">The path of the scene to add.</param>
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
    /// Creates a unique folder for the new scene based on the project name at the Assed/Scenes directory.
    /// </summary>
    /// <param name="projectName">The name of the project.</param>
    /// <returns>The path of the created folder.</returns>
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
}