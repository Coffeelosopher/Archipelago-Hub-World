using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.IO;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class IslandPortalController : MonoBehaviour
{
    // Instead of a plain string, we use a custom attribute to show a dropdown in the Inspector.
    #if UNITY_EDITOR
    [SceneDropdown]
    #endif
    public string targetScene; 

    private bool playerInside = false;
    private float timeInside = 0f;
    private Coroutine checkCoroutine;
    bool isLoaded = false;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = true;
            checkCoroutine = StartCoroutine(CheckPlayerInside());
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
            timeInside = 0f;
            if (checkCoroutine != null)
                StopCoroutine(checkCoroutine);
        }
    }

    IEnumerator CheckPlayerInside()
    {
        while (playerInside)
        {
            timeInside += Time.deltaTime;
            if (timeInside >= 0.1f)
            {
                if (!string.IsNullOrEmpty(targetScene))
                {
                    if (!isLoaded)
                    {
                        SceneManager.UnloadSceneAsync(Global.Manager.mainHubPath);
                        SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Additive).completed +=
                            (op) =>
                            {
                                // Set the active scene using the scene name without extension.
                                SceneManager.SetActiveScene(
                                    SceneManager.GetSceneByName(Path.GetFileNameWithoutExtension(targetScene)));
                            };
                        Cursor.lockState = CursorLockMode.None;
                        Cursor.visible = true;
                        isLoaded = true;
                    }
                }
                else
                {
                    Debug.LogError("Target scene not set!");
                }
                yield break;
            }
            yield return null;
        }
    }
}

#if UNITY_EDITOR
// Custom attribute to mark the field for a scene dropdown.
public class SceneDropdownAttribute : PropertyAttribute { }

// Custom property drawer to display a dropdown listing all scene assets 
// in the parent folder of the scene that the GameObject is part of.
[CustomPropertyDrawer(typeof(SceneDropdownAttribute))]
public class SceneDropdownPropertyDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        // Get the MonoBehaviour that owns this property.
        MonoBehaviour mono = property.serializedObject.targetObject as MonoBehaviour;
        if (mono == null)
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }

        // Get the scene asset path of the scene containing the GameObject.
        string scenePath = mono.gameObject.scene.path;
        if (string.IsNullOrEmpty(scenePath))
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }

        // Get the folder of the scene file.
        string sceneFolder = Path.GetDirectoryName(scenePath);
        DirectoryInfo parentDir = Directory.GetParent(sceneFolder);
        if (parentDir == null)
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }
        
        // Convert the full system path to a Unity-relative path.
        string parentFolder = "Assets" + parentDir.FullName.Substring(Application.dataPath.Length).Replace("\\", "/");

        // Find all Scene assets (*.unity) in the parent folder.
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new string[] { parentFolder });
        string[] scenePaths = new string[sceneGuids.Length];
        string[] sceneNames = new string[sceneGuids.Length];
        for (int i = 0; i < sceneGuids.Length; i++)
        {
            scenePaths[i] = AssetDatabase.GUIDToAssetPath(sceneGuids[i]);
            sceneNames[i] = Path.GetFileNameWithoutExtension(scenePaths[i]);
        }

        // Determine the current index based on the property's value.
        int currentIndex = System.Array.IndexOf(scenePaths, property.stringValue);
        if (currentIndex < 0)
            currentIndex = 0;

        // Display the dropdown popup.
        int selectedIndex = EditorGUI.Popup(position, label.text, currentIndex, sceneNames);
        property.stringValue = scenePaths[selectedIndex];
    }
}
#endif
