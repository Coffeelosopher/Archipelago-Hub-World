using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Handles project startup events in the Unity Editor.
/// </summary>
[InitializeOnLoad]
public static class ProjectStartupHandler
{
    static ProjectStartupHandler()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    /// <summary>
    /// Called when the play mode state changes. Opens the main scene if the default scene is active.
    /// </summary>
    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            // Check if the active scene is the default empty scene
            if (IsDefaultSceneActive())
            {
                // Open the main scene
                string mainScenePath = GetMainScenePath();
                if (!string.IsNullOrEmpty(mainScenePath))
                {
                    EditorSceneManager.OpenScene(mainScenePath);
                }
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