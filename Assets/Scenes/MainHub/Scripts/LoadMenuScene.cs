using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// This class is responsible for loading the Menu Scene if it is not already loaded.
/// </summary>
public class LoadMenuScene : MonoBehaviour
{
    /// <summary>
    /// A flag to ensure the scene is loaded only once.
    /// </summary>
    float loadScene = 0;

    /// <summary>
    /// Checks if the Menu Scene is loaded and loads it if not.
    /// </summary>
    void Update()
    {
        if(loadScene == 0)
        {
            if (!SceneManager.GetSceneByName("UI/Menu/Scenes/Menu").isLoaded)
            {
                SceneManager.LoadSceneAsync("UI/Menu/Scenes/Menu", LoadSceneMode.Additive);
            }
            loadScene +=1;
        }
    }
}
