#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class BuildSettingsHelper
{
    [InitializeOnLoadMethod]
    private static void OnEditorLoad()
    {
        EditorApplication.delayCall += AddAllScenesToBuildSettings;
    }

    /// <summary>
    /// Adds all scenes found in specified directories to the build settings, so the developer doesn't have to do it
    /// manually.
    /// </summary>
    public static void AddAllScenesToBuildSettings()
    {
        // Refresh the AssetDatabase to ensure all assets are imported
        AssetDatabase.Refresh();

        // Find all scene assets in the specified directories
        string[] guids =
            AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes", "Assets/CoreLevels", "Assets/UI", "Assets/IslandEditor/Islands", "Assets/UserContent" });
        Debug.Log("Found " + guids.Length + " scenes in 'Assets/Scenes' and 'Assets/CoreLevels'.");

        // Create an array to hold the build settings scenes
        EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[guids.Length];
        Debug.Log("Adding scenes to build settings: ");
        
        // Convert GUIDs to asset paths and add them to the build settings scenes array
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            scenes[i] = new EditorBuildSettingsScene(path, true);
            //Debug.Log("Found scene: " + path);
        }

        // Assign the scenes array to the build settings
        EditorBuildSettings.scenes = scenes;
        Debug.Log("All scenes have been added to the build settings.");
        
        // Ensure the main scene is at index zero in the build settings
        BuildOrderHelper.EnsureMainSceneAtIndexZero();
    }
}
#endif
