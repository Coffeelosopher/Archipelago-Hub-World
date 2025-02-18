//#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;

public class Menu : MonoBehaviour
{
    [SerializeField] private GameObject menuCanvas;
    public void onHubButton()
    {
        menuCanvas.SetActive(false);
          
        SceneManager.UnloadSceneAsync(SceneManager.GetActiveScene().name);
        SceneManager.LoadSceneAsync("Scenes/Hub/Scenes/SampleScene", LoadSceneMode.Additive).completed += (op) =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName("Scenes/Hub/Scenes/SampleScene"));
        };
        Time.timeScale = 1f;
    }
    
    public void onQuitButton()
    {
        Application.Quit();

        #if UNITY_EDITOR
        if (UnityEditor.EditorApplication.isPlaying)
        {
            UnityEditor.EditorApplication.isPlaying = false;
        }
        #endif
    }
    
    public void onPlayButton()
    {
        menuCanvas.SetActive(false);
        if (!SceneManager.GetSceneByName("Scenes/Hub/Scenes/SampleScene").isLoaded)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        Time.timeScale = 1;
    }
}
//#endif
