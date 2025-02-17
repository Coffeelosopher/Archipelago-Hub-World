using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles project startup events in the Unity Editor.
/// </summary>
[InitializeOnLoad]
public static class ProjectStartupHandler
{
    static ProjectStartupHandler()
    {
        EditorApplication.update += OnProjectLoad;
    }

    /// <summary>
    /// Called when the project is loaded. Opens the main scene if the default scene is active.
    /// </summary>
    private static void OnProjectLoad()
    {
        // Run only once when Unity finishes initializing
        EditorApplication.update -= OnProjectLoad;

        // Check if the active scene is the default empty scene
        if (IsDefaultSceneActive())
        {
            // Open the main scene
            string mainScenePath = GetMainScenePath(); 
            if (!string.IsNullOrEmpty(mainScenePath))
            {
                Debug.Log("Opening main scene: " + mainScenePath);
                EditorSceneManager.OpenScene(mainScenePath);
                EditorSceneManager.OpenScene("Assets/UI/Menu/Scenes/Menu.unity", OpenSceneMode.Additive);
                //EditorSceneManager.OpenScene("Assets/Scenes/Hub/Scenes/SampleScene.unity", OpenSceneMode.Additive);
            }
        }
    }

    /// <summary>
    /// Checks if the active scene is the default empty scene.
    /// </summary>
    /// <returns>True if the active scene is the default empty scene, otherwise false.</returns>
    private static bool IsDefaultSceneActive()
    {
        // Default scenes have no saved path or are named "Untitled"
        return string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path) 
               || EditorSceneManager.GetActiveScene().name.StartsWith("Untitled");
    }

    /// <summary>
    /// Gets the path of the main scene from the build settings.
    /// </summary>
    /// <returns>The path of the main scene if found, otherwise null.</returns>
    private static string GetMainScenePath()
    {
        // Fetch the first enabled scene in build settings
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled && !string.IsNullOrEmpty(scene.path))
            {
                return scene.path;
            }
        }
        return null;
    }
}
