using Unity.VisualScripting;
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

        if (UnityEditor.EditorApplication.isPlaying)
        {
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }
    
    public void onPlayButton()
    {
        menuCanvas.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1;
    }
    
}
