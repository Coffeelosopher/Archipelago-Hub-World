using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadIslandSelector : MonoBehaviour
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
            if (!SceneManager.GetSceneByName("UI/IslandSelector/Scenes/IslandSelector").isLoaded)
            {
                SceneManager.LoadSceneAsync("UI/IslandSelector/Scenes/IslandSelector", LoadSceneMode.Additive);
            }
            loadScene +=1;
        }
    }
}
