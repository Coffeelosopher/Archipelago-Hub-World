using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class StartupSceneLoader
{
    static StartupSceneLoader()
    {
        LoadMainScene();
        // EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    [InitializeOnLoadMethod]
    private static void LoadMainScene()
    {
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        EditorSceneManager.OpenScene(GetMainScenePath());
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            // Ensure the main scene is the only one loaded when entering play mode
            if (EditorSceneManager.GetActiveScene().path != GetMainScenePath())
            {
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                EditorSceneManager.OpenScene(GetMainScenePath());
            }
        }
    }

    private static string GetMainScenePath()
    {
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled && !string.IsNullOrEmpty(scene.path))
            {
                return scene.path;
            }
        }
        return null;
    }
}