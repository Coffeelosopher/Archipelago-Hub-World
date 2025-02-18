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

    public static void AddAllScenesToBuildSettings()
    {
        // Refresh the AssetDatabase to ensure all assets are imported
        AssetDatabase.Refresh();

        string[] guids =
            AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes", "Assets/CoreLevels", "Assets/UI" });
        Debug.Log("Found " + guids.Length + " scenes in 'Assets/Scenes' and 'Assets/CoreLevels'.");

        EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[guids.Length];
        Debug.Log("Adding scenes to build settings: ");
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            scenes[i] = new EditorBuildSettingsScene(path, true);
            Debug.Log("Found scene: " + path);
        }

        EditorBuildSettings.scenes = scenes;
        Debug.Log("All scenes have been added to the build settings.");
        
        BuildOrderHelper.EnsureMainSceneAtIndexZero();
    }
}
#endif
