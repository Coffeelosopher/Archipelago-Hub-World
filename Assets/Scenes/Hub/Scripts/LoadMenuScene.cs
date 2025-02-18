using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadMenuScene : MonoBehaviour
{
    // If the Menu Scene is not already loaded, it is loaded.
    // This is necessary due to the way Unity loads scenes in the built project.
    float loadScene = 0;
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
