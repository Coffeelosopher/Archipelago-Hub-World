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
        SceneManager.LoadSceneAsync(Global.Manager.mainHubPath, LoadSceneMode.Additive).completed += (op) =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(Global.Manager.mainHubPath));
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
        if (!SceneManager.GetSceneByName(Global.Manager.mainHubPath).isLoaded)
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
