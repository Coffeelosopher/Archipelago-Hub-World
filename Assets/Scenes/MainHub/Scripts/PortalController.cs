using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Controls the portal behavior, including detecting player entry and exit,
/// and transitioning to the target scene.
/// </summary>
public class PortalController : MonoBehaviour
{
    /// <summary>
    /// The name of the target scene to load when the player enters the portal.
    /// </summary>
    public string targetScene; 

    private bool playerInside = false;
    private float timeInside = 0f;

    /// <summary>
    /// The coroutine that checks if the player is inside the portal.
    /// </summary>
    private Coroutine checkCoroutine;

    /// <summary>
    /// Called when another collider enters the portal's trigger collider.
    /// </summary>
    /// <param name="other">The collider that entered the trigger.</param>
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

    /// <summary>
    /// Called when another collider exits the portal's trigger collider.
    /// </summary>
    /// <param name="other">The collider that exited the trigger.</param>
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

    /// <summary>
    /// Coroutine that checks if the player is inside the portal and handles scene transition.
    /// </summary>
    /// <returns>An IEnumerator for the coroutine.</returns>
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