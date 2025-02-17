using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadMenuScene : MonoBehaviour
{
    // Update is called once per frame
    float loadScene = 0;
    void Update()
    {
        if(loadScene == 0)
        {
            if (!SceneManager.GetSceneByName("UI/Menu/Scenes/Menu").isLoaded)
            {
                //SceneManager.UnloadSceneAsync("UI/Menu/Scenes/Menu");
                SceneManager.LoadSceneAsync("UI/Menu/Scenes/Menu", LoadSceneMode.Additive);
            }
            loadScene +=1;
        }
    }
}
