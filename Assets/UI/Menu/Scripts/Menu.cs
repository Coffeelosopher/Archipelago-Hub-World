using UnityEngine;
using UnityEngine.SceneManagement;

public class Menu : MonoBehaviour
{
    [SerializeField] private GameObject menuCanvas;
    /// <summary>
    /// Handles the event when the Hub button is pressed.
    /// Deactivates the menu canvas, unloads the current scene, and loads the main hub scene.
    /// </summary>
    public void onHubButton()
    {
        menuCanvas.SetActive(false);
        
          
        SceneManager.UnloadSceneAsync(SceneManager.GetActiveScene().name);
        SceneManager.LoadSceneAsync(Global.Manager.mainHubPath, LoadSceneMode.Additive).completed += (op) =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(Global.Manager.mainHubName));
        };
        Time.timeScale = 1f;
    }
     
    /// <summary>
    /// Handles the event when the Quit button is pressed. Application.Quit() only works in the built .exe file.
    /// </summary>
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
    
    /// <summary>
    /// Resumes the game by setting the menu canvas to inactive and setting the time scale to 1.
    /// </summary>
    public void onResumeButton()
    {
        menuCanvas.SetActive(false);
        if (!SceneManager.GetSceneByName(Global.Manager.mainHubName).isLoaded)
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
