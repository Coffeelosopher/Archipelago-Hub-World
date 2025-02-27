using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [Header("Camera Objects")]
    public GameObject mainCamera;
    public GameObject secondCamera;
    public RocketCamera RocketCam;

    private void Start()
    {
        DisableNonMainCameras();
    }

    private void Update()
    {
        HandleInput();
    }

    private void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.V))
        {
            ToggleView();
        }
    }
    
    private void ToggleView() {
        if (mainCamera.activeSelf)
        {
            ShowSecondView();
            RocketCam.FirstPerson = true;
        }
        else
        {
            ShowMainView();
            RocketCam.FirstPerson = false;
        }
    }
    
    private void ShowSecondView()
    {
        secondCamera.SetActive(true);
        mainCamera.SetActive(false);
    }
    
    private void ShowMainView()
    {
        secondCamera.SetActive(false);
        mainCamera.SetActive(true);
    }
    
    private void DisableNonMainCameras()
    {
        // Disable all cameras except the main camera, add more cameras here if needed
        secondCamera.SetActive(false);
    }
}
