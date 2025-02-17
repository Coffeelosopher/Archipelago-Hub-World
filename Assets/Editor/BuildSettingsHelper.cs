#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public class BuildSettingsHelper
{
    static BuildSettingsHelper()
    {
        AddAllScenesToBuildSettings();
    }

    public static void AddAllScenesToBuildSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes", "Assets/CoreLevels", "Assets/UI" });

        EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[guids.Length];

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            scenes[i] = new EditorBuildSettingsScene(path, true);
        }

        EditorBuildSettings.scenes = scenes;
        Debug.Log("All scenes from 'Assets/Scenes' have been added to the build settings.");
    }
}
#endif