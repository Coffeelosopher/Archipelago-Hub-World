using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

public class MagnifyingGlass : MonoBehaviour
{
    [Header("Inspection Settings")]
    public float maxInspectionDistance = 30f;
    public LayerMask inspectionLayer;
    public KeyCode toggleInspectKey = KeyCode.Q;

    [Header("Player Controller Reference (Optional)")]
    public CameraFirstPerson cameraFirstPerson;

    [Header("Scale Manipulation")]
    public KeyCode scaleManipulationKey = KeyCode.O;
    public float scaleMultiplier = 1.1f;

    // Reference to the ComponentInspector script (assign via Inspector)
    [FormerlySerializedAs("inspectCanvas")] public GameObject inspectCanvas;

    private Camera playerCamera;
    private bool isInspecting;
    private GameObject lastInspectedObject;
    private GameObject currentInspectedObject;
    private ComponentInspector componentInspector;

    void Start()
    {
        componentInspector = inspectCanvas.GetComponent<ComponentInspector>();
        EnsureEventSystem();
        playerCamera = Camera.main;
        // Initially hide the inspection UI
        if(componentInspector != null)
        {
            componentInspector.SetActive(false);
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleInspectKey))
        {
            if (isInspecting)
                StopInspection();
            else
                StartInspection();
        }

        if (isInspecting)
        {
            UpdateInspection();

            if (Input.GetKeyDown(scaleManipulationKey) && currentInspectedObject != null)
            {
                currentInspectedObject.transform.localScale *= scaleMultiplier;
            }
        }
    }

    private void StartInspection()
    {
        isInspecting = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (cameraFirstPerson != null)
            cameraFirstPerson.enabled = false;
        if (componentInspector != null)
        {
            componentInspector.SetActive(true);
        }
    }

    private void StopInspection()
    {
        isInspecting = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (cameraFirstPerson != null)
            cameraFirstPerson.enabled = true;
        if (componentInspector != null)
        {
            componentInspector.SetActive(false);
            // componentInspector.GetComponent();
        }
        lastInspectedObject = null;
    }

    private void UpdateInspection()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        if (Physics.Raycast(ray, out RaycastHit hit, maxInspectionDistance, inspectionLayer))
        {
            currentInspectedObject = hit.collider.gameObject;
            if (currentInspectedObject != lastInspectedObject && inspectCanvas != null)
            {
                componentInspector.DisplayObjectInfo(currentInspectedObject);
                lastInspectedObject = currentInspectedObject;
            }
        }
        else
        {
            currentInspectedObject = null;
            if (inspectCanvas != null)
            {
                componentInspector.ClearDisplay();
            }
            lastInspectedObject = null;
        }
    }
}
