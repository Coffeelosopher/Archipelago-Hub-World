using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Helper class for managing the build order of scenes in the Unity Editor.
/// </summary>
public class BuildOrderHelper
{
    /// <summary>
    /// Ensures that the main scene is at index 0 in the build settings.
    /// </summary>
    public static void EnsureMainSceneAtIndexZero()
    {
        // Get the list of scenes in the current build settings
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();

        // Find the main scene in the current build settings
        EditorBuildSettingsScene mainScene = scenes.FirstOrDefault(s => s.path == Global.Manager.mainHubPath);

        if (mainScene == null)
        {
            // Add the main scene if missing
            scenes.Insert(0, new EditorBuildSettingsScene(Global.Manager.mainHubPath, true));
            Debug.LogWarning("Main scene not found. Added to build settings at index 0.");
        }
        else if (scenes.IndexOf(mainScene) != 0)
        {
            // Move the main scene to index 0
            scenes.Remove(mainScene);
            scenes.Insert(0, mainScene);
            Debug.Log("Main scene moved to index 0.");
        }
        else
        {
            Debug.Log("Main scene already at index 0.");
        }

        // Remove duplicates and update build settings
        EditorBuildSettings.scenes = scenes.Distinct().ToArray();
    }
}