using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ExitLevelEditor : MonoBehaviour
{
    private string sceneToLoad = "Scenes/Hub/Scenes/SampleScene";

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) 
        {
            SceneManager.LoadScene(sceneToLoad);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}