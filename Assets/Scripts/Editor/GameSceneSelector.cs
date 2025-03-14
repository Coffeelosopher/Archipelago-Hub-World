using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class GameSceneSelector : EditorWindow
{
    private Vector2 scrollPos;
    private List<string> scenePaths = new List<string>();

    // Callback that will be set by IslandPreviewWindow.
    public static Action<string> OnSceneSelected;

    [MenuItem("Tools/Scene Selector")]
    public static void ShowWindow()
    {
        GetWindow<GameSceneSelector>("Scene Selector");
    }

    private void OnEnable()
    {
        RefreshSceneList();
    }

    private void RefreshSceneList()
    {
        scenePaths.Clear();

        // Search for all scene assets in the UserContent folder.
        string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/UserContent" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (IsValidPath(path))
            {
                scenePaths.Add(path);
            }
        }
    }

    /// <summary>
    /// Returns true if the scene is not already inside an Island folder.
    /// </summary>
    private bool IsValidPath(string path)
    {
        // Exclude scenes that are already inside an Island folder.
        return !path.Contains("/Island/");
    }

    private void OnGUI()
    {
        GUILayout.Label("Available Scenes", EditorStyles.boldLabel);

        if (GUILayout.Button("Refresh", GUILayout.Width(100)))
        {
            RefreshSceneList();
        }

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        foreach (string path in scenePaths)
        {
            string buttonText = GetDisplayName(path);

            // Check if an Island folder exists next to this scene.
            string sceneDirectory = Path.GetDirectoryName(path);
            string islandFile = Path.Combine(sceneDirectory, "Island", Path.GetFileNameWithoutExtension(path)+"_Island.unity");
            Debug.LogError(islandFile);
            if (File.Exists(islandFile))
            {
                buttonText += " [Island exists]";
            }

            if (GUILayout.Button(buttonText, GUILayout.Height(20)))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    // Invoke the callback instead of directly opening the scene.
                    Debug.LogWarning("PATH PATH PATH: " + path);
                    OnSceneSelected?.Invoke(path);
                    Close();
                }
            }
        }
        EditorGUILayout.EndScrollView();
    }

    private string GetDisplayName(string path)
    {
        // For example, if the scene path is Assets/UserContent/Level1/SomeScene.unity,
        // this method extracts Level1 and the scene name.
        string[] parts = path.Split('/');
        string levelName = "";
        string sceneName = System.IO.Path.GetFileNameWithoutExtension(path);

        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == "UserContent" && i + 2 < parts.Length)
            {
                levelName = parts[i + 2]; // Get the level folder.
                break;
            }
        }

        return $"{levelName}/{sceneName}";
    }
}
