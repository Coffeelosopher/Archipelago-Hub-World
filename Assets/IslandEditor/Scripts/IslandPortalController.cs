using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class IslandPortalController : MonoBehaviour
{
    private Collider portalCollider;

    public string SceneToLoad;

    private void Start()
    {
        portalCollider = GetComponentInChildren<Collider>();
        if (portalCollider == null)
        {
            Debug.LogError("Collider component not found on any child of the GameObject.");
        }
        else
        {
            Debug.Log("Collider component found on a child GameObject.");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("OnTriggerEnter called with: " + other.gameObject.name);
        if (other.gameObject.CompareTag("Player"))
        {
            Debug.Log("Player entered the portal.");
            LoadScene();
        }
    }

    private void LoadScene()
    {
        if (!string.IsNullOrEmpty(SceneToLoad))
        {
            Debug.Log("Loading Scene: " + SceneToLoad);

            // Unload all currently loaded scenes
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded)
                {
                    SceneManager.UnloadSceneAsync(scene);
                }
            }

            // Load the new scene in single mode
            SceneManager.LoadSceneAsync(SceneToLoad, LoadSceneMode.Single).completed +=
                (op) => { SceneManager.SetActiveScene(SceneManager.GetSceneByName(SceneToLoad)); };
        }
        else
        {
            Debug.LogError("Target scene not set!");
        }
    }
}