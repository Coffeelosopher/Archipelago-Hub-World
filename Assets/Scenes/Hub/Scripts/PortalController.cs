using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class PortalController : MonoBehaviour
{
    public string targetScene; 
    private bool playerInside = false;
    private float timeInside = 0f;
    private Coroutine checkCoroutine;

    void OnTriggerEnter(Collider other)
    {
        Debug.Log("Player entered portal");
        if (other.CompareTag("Player"))
        {
            playerInside = true;
            checkCoroutine = StartCoroutine(CheckPlayerInside());
            Debug.Log("Player entered portal");
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
            timeInside = 0f;
            if (checkCoroutine != null)
                StopCoroutine(checkCoroutine);
        }
    }

    private IEnumerator CheckPlayerInside()
    {
        while (playerInside)
        {
            timeInside += Time.deltaTime;
            if (timeInside >= 0.1f)
            {
                if (!string.IsNullOrEmpty(targetScene))
                {
                    SceneManager.UnloadSceneAsync(Global.Manager.mainHubPath);
                    SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Additive).completed +=
                        (op) =>
                        {
                            SceneManager.SetActiveScene(SceneManager.GetSceneByName(targetScene));
                        };
                }
                else
                    Debug.LogError("Target scene not set!");
                yield break;
            }
            yield return null;
        }
    }
}