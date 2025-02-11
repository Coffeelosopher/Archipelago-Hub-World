using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class PortalController : MonoBehaviour
{
    private bool playerInside = false;
    private float timeInside = 0f;
    private Coroutine checkCoroutine;

    void OnTriggerEnter(Collider other)
    {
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
            {
                StopCoroutine(checkCoroutine);
            }
        }
    }

    private IEnumerator CheckPlayerInside()
    {
        while (playerInside)
        {
            timeInside += Time.deltaTime;
            Debug.Log("Time inside: " + timeInside);
            if (timeInside >= 3f)
            {
                SceneManager.UnloadScene(this.gameObject.scene.name);
                SceneManager.LoadScene("testscene");
                yield break;
            }
            yield return null;
        }
    }
}