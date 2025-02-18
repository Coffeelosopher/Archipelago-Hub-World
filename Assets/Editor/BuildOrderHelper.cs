using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BuildOrderHelper
{
    // Update this path to your main scene's location
    private const string MainScenePath = "Assets/Scenes/Hub/Scenes/SampleScene.unity";

    [MenuItem("Tools/Ensure Main Scene at Index 0")]
    public static void EnsureMainSceneAtIndexZero()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();

        // Find the main scene in the current build settings
        EditorBuildSettingsScene mainScene = scenes.FirstOrDefault(s => s.path == MainScenePath);

        if (mainScene == null)
        {
            // Add the main scene if missing
            scenes.Insert(0, new EditorBuildSettingsScene(MainScenePath, true));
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