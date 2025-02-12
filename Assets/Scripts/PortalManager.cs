using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class PortalManager : MonoBehaviour
{
    public GameObject portalPrefab;
    public Vector3[] portalPositions; 
    public GameObject textPrefab; 

    private GameObject player; 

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
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
            scenes.Add(sceneName);
        }

        string mainScene = SceneManager.GetActiveScene().name;
        scenes.Remove(mainScene);

        if (portalPositions.Length < scenes.Count)
        {
            Debug.LogError("Not enough portal positions assigned in the PortalManager!");
            return;
        }

        for (int i = 0; i < scenes.Count; i++)
        {
            GameObject portal = Instantiate(portalPrefab, portalPositions[i], Quaternion.identity);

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
        }
    }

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

        // Add a script to rotate the text towards the player
        textObject.AddComponent<FacePlayer>();
    }
}