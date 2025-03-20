using UnityEngine;

/// <summary>
/// Manages the camera views, allowing toggling between the main and second camera.
/// </summary>
public class CameraManager : MonoBehaviour
{
    [Header("Camera Objects")]
    public GameObject mainCamera;
    public GameObject secondCamera;
    public RocketCamera RocketCam;
    public bool isThirdPerson;

    private void Start()
    {
        DisableNonMainCameras();
        isThirdPerson = true;
    }

    private void Update()
    {
        HandleInput();
    }

    /// <summary>
    /// Handles the V-Key input to toggle between the main and second camera views.
    /// </summary>
    private void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.V))
        {
            ToggleView();
        }
    }
    
    /// <summary>
    /// Toggles between the main and second camera views.
    /// </summary>
    private void ToggleView() {
        if (mainCamera.activeSelf)
        {
            ShowSecondView();
            RocketCam.FirstPerson = true;
            // Hides player model in first person rocket cam by removing it from the culling mask
            RocketCam.GetComponent<Camera>().cullingMask &= ~(1 << LayerMask.NameToLayer("Player Model"));
        }
        else
        {
            ShowMainView();
            RocketCam.FirstPerson = false;
            // Shows player model in first person rocket cam by adding it back to the culling mask
            RocketCam.GetComponent<Camera>().cullingMask |= (1 << LayerMask.NameToLayer("Player Model"));
        }

        isThirdPerson = !isThirdPerson;
    }
    
    /// <summary>
    /// Shows the second camera view and hides the main camera view.
    /// </summary>
    private void ShowSecondView()
    {
        secondCamera.SetActive(true);
        mainCamera.SetActive(false);
    }
    
    /// <summary>
    /// Shows the main camera view and hides the second camera view.
    /// </summary>
    private void ShowMainView()
    {
        secondCamera.SetActive(false);
        mainCamera.SetActive(true);
    }
    
    /// <summary>
    /// Disable all cameras except the main camera, add more cameras here if needed
    /// </summary>
    private void DisableNonMainCameras()
    {
        secondCamera.SetActive(false);
    }
}
