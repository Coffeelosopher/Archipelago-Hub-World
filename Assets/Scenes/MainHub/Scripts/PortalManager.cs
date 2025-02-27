using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// Manages the creation and placement of portals in the scene.
/// </summary>
public class PortalManager : MonoBehaviour
{
    public GameObject portalPrefab;
    public Vector3 startingPosition;
    public GameObject textPrefab;
    
    private GameObject player;

    /// <summary>
    /// Initializes the PortalManager, finds the player, and creates portals for each scene.
    /// </summary>
    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("Player not found! Make sure the player has the 'Player' tag.");
            return;
        }

        List<string> scenes = new List<string>();
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            
            if(!scenePath.Contains("Assets/Scenes"))
            {
                continue;
            }
            
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);

            if (!string.IsNullOrEmpty(sceneName) && sceneName != SceneManager.GetActiveScene().name)
            {
                scenes.Add(sceneName);
            }
        }

        string currentScene = SceneManager.GetSceneByName("Scenes/Hub/Scenes/SampleScene").name;
        scenes.Remove(currentScene);

        Vector3 currentPosition = startingPosition;

        for (int i = 0; i < scenes.Count; i++)
        {
            GameObject portal = Instantiate(portalPrefab, currentPosition, Quaternion.identity);
            Debug.Log("Created portal for scene: " + scenes[i]);
            PortalController portalController = portal.GetComponent<PortalController>();
            if (portalController != null)
            {
                portalController.targetScene = scenes[i];
            }
            else
            {
                Debug.LogError("Portal prefab does not have a PortalController component!");
            }

            CreateTextAbovePortal(portal, scenes[i]);

            currentPosition.x += 10;
        }
    }

    /// <summary>
    /// Creates a text object above the portal displaying the scene name.
    /// </summary>
    /// <param name="portal">The portal GameObject.</param>
    /// <param name="sceneName">The name of the scene.</param>
    private void CreateTextAbovePortal(GameObject portal, string sceneName)
    {
        if (textPrefab == null)
        {
            Debug.LogError("Text prefab is not assigned in the PortalManager!");
            return;
        }

        GameObject textObject = Instantiate(textPrefab, portal.transform.position + Vector3.up * 8, Quaternion.identity);
        textObject.name = sceneName + "_Text";

        TMPro.TextMeshPro textMesh = textObject.GetComponent<TMPro.TextMeshPro>();
        if (textMesh != null)
        {
            textMesh.text = sceneName;
        }
        else
        {
            Debug.LogError("Text prefab does not have a TextMeshPro component!");
        }

        textObject.AddComponent<FacePlayer>();
    }
}
