using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Security.Cryptography;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;


public class DoorScript : MonoBehaviour
{
    private Quaternion endRotation = Quaternion.Euler(-90f, 0, 90f);
    private float lightIncrement = -0.05f;
    public float rotationIncrement = 75;

    void Start()
    {
        
    }

    void Update()
    {
        transform.rotation = Quaternion.RotateTowards(transform.rotation, endRotation, rotationIncrement*Time.deltaTime);
        if(Mathf.Abs(rotationIncrement) > 15)
        {
            rotationIncrement *= 0.99f;
        }
        if (GameObject.Find("doorLight").GetComponent<Light>().range < 3 || lightIncrement < 0)
        {
            GameObject.Find("doorLight").GetComponent<Light>().range += lightIncrement;
        }
        if (Input.GetKey("escape"))
        {
            Application.Quit();
        }
    }

    void OnMouseOver()
    {
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
        {
            SceneManager.UnloadSceneAsync("Assets/UserContent/inf4097/odinTest/Scenes/IntroScene.unity");
            
            SceneManager.LoadScene("Assets/UserContent/inf4097/odinTest/Scenes/OdinScene.unity", LoadSceneMode.Single);
            SceneManager.LoadScene(Global.Manager.menuPath, LoadSceneMode.Additive);
            
            Scene scene = SceneManager.GetSceneByName("OdinScene");
            SceneManager.SetActiveScene(scene);
        }
        
    }

    void OnMouseEnter()
    {
        endRotation = Quaternion.Euler(-90f, 60f, 90f);
        lightIncrement = 0.01f;
        rotationIncrement = 75f;
        GetComponent<AudioSource>().Play();
    }

    void OnMouseExit()
    {
        endRotation = Quaternion.Euler(-90f, 0f, 90f);
        lightIncrement = -0.03f;
        rotationIncrement = 75f;
        GetComponent<AudioSource>().Play();
    }
}
