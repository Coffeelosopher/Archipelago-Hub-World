using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ProjectStartupHandler
{
    static ProjectStartupHandler()
    {
        EditorApplication.update += OnProjectLoad;
    }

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
                EditorSceneManager.OpenScene(mainScenePath);
            }
        }
    }

    private static bool IsDefaultSceneActive()
    {
        // Default scenes have no saved path or are named "Untitled"
        return string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path) 
               || EditorSceneManager.GetActiveScene().name.StartsWith("Untitled");
    }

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