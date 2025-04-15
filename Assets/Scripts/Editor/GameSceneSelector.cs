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


    public static void ShowWindow()
    {
        GetWindow<GameSceneSelector>("Scene Selector");
    }

 

    /// <summary>
    /// Returns true if the scene is not already inside an Island folder.
    /// </summary>
    private bool IsValidPath(string path)
    {
        // Exclude scenes that are already inside an Island folder.
        return !path.Contains("/Island/");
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
