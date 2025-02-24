using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ExitLevelEditor : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) 
        {
            if (SceneManager.sceneCount == 1)
            {
                SceneManager.LoadScene(Global.Manager.mainHubPath);
                return;
            }
            SceneManager.UnloadSceneAsync(SceneManager.GetActiveScene().name);
            SceneManager.LoadSceneAsync(Global.Manager.mainHubPath, LoadSceneMode.Additive).completed += (op) =>
            {
                SceneManager.SetActiveScene(SceneManager.GetSceneByName(Global.Manager.mainHubPath));
            };
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}