using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Reflection;
using System.Linq;
using System.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MagnifyingGlass : MonoBehaviour
{
    [Header("Inspection Settings")]
    public float maxInspectionDistance = 30f;
    public LayerMask inspectionLayer;
    public KeyCode inspectKey = KeyCode.Mouse1;

    public List<string> excludedComponents;
    
    [Header("Script References")]
    public magnifierController magnifierController;
    public ToolSwitcher toolSwitcher;

    [Header("UI References")]
    public GameObject inspectionPanel;
    public GameObject tooltipPanel;
    public GameObject scrollAreaContent;
    public ComponentInspector componentInspector;
    public Text prefabBrowserPathText;
    public Text prefabHierarchyPathText;
    public GameObject pathPanel;
    public GameObject collapsiblePrefab;
    public GameObject player;
    public GameObject cameraManager;

    private Camera playerCamera;
    private CameraFirstPerson firstPersonCam;
    private bool isInspecting;
    private GameObject lastInspectedObject;
    private GameObject currentInspectedObject; // Tracks the currently inspected object
    // public magnifierController magnifierController;
    private bool isNavigating;
    
    // private List<GameObject> collapsibles = new List<GameObject>();
    // private Component[] components;
    private Dictionary<Component, GameObject> components;

    void Start()
    {
        playerCamera = Camera.main;
        inspectionPanel.SetActive(false);
        tooltipPanel.SetActive(false);
        firstPersonCam = playerCamera.GetComponent<CameraFirstPerson>();
        components = new Dictionary<Component, GameObject>();
    }

    void OnEnable()
    {
        playerCamera = Camera.main;
        firstPersonCam = playerCamera.GetComponent<CameraFirstPerson>();
    }

    void Awake()
    {
        playerCamera = Camera.main;
        firstPersonCam = playerCamera.GetComponent<CameraFirstPerson>();
    }

    void Update()
    {
        HandleInspectionInput();

        if (Input.GetKeyDown(KeyCode.C))
        {
            CopyToClipboard(prefabBrowserPathText.text);
        }

        if (Input.GetKeyDown(KeyCode.Mouse0) && isInspecting && !isNavigating)
        {
            isNavigating = true;
            magnifierController.lockMagnifierON = true;
            firstPersonCam.lockCamera = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            
            // lock the player rotation
            if (!player.GetComponent<PlayerController>().isGrounded)
            {
                player.GetComponent<RocketBoots>().enabled = false;
                player.GetComponent<Rigidbody>().isKinematic = true;
                firstPersonCam.GetComponent<CameraFirstPerson>().enabled = false;
            }
            
            // Disable the v switching from third person to first person and vice versa
            cameraManager.GetComponent<CameraManager>().enabled = false;
            
            AddComponentUI();
            Debug.Log("Navigating");
        }
        else if (Input.GetKeyDown(KeyCode.Mouse1) && isInspecting && isNavigating)
        {
            isNavigating = false;
            magnifierController.lockMagnifierON = false;
            firstPersonCam.lockCamera = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            
            // unlock the player rotation
            if (!player.GetComponent<PlayerController>().isGrounded)
            {
                player.GetComponent<RocketBoots>().enabled = true;
            }
            firstPersonCam.GetComponent<CameraFirstPerson>().enabled = true;
            player.GetComponent<Rigidbody>().isKinematic = false;
            cameraManager.GetComponent<CameraManager>().enabled = true;
            
            Debug.Log("Not Navigating");
        }
    }

    private void HandleInspectionInput()
    {
        if (magnifierController.magnifierON || magnifierController.lockMagnifierON)
        {
            StartInspection();
        }
        if (Input.GetKeyUp(inspectKey) && isInspecting && !isNavigating)
        {
            StopInspection();
        }

        if (isInspecting && !isNavigating)
        {
            UpdateInspection();
        }
    }

    private void StartInspection()
    {
        isInspecting = true;
        inspectionPanel.SetActive(true);
        tooltipPanel.SetActive(true);
        toolSwitcher.enabled = false;
    }

    private void StopInspection()
    {
        isInspecting = false;
        inspectionPanel.SetActive(false);
        lastInspectedObject = null;
        tooltipPanel.SetActive(false);
        toolSwitcher.enabled = true;
    }

    private void UpdateInspection()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        if (Physics.Raycast(ray, out RaycastHit hit, maxInspectionDistance, inspectionLayer))
        {
            GameObject inspectedObject = hit.collider.gameObject;
            currentInspectedObject = inspectedObject; // Update current inspected object
            if (inspectedObject != lastInspectedObject)
            {
                // Start asynchronous UI update for new inspected object.
                StopCoroutine("DisplayObjectInfoCoroutine");
                components.Clear();
                ClearDisplay();
                StartCoroutine(DisplayObjectInfoCoroutine(inspectedObject));
                lastInspectedObject = inspectedObject;
            }
            // Debug.Log("Inspected Object: " + inspectedObject.name);
        }
        else
        {
            components.Clear();
            currentInspectedObject = null;
            ClearDisplay();
            lastInspectedObject = null;
        }
    }

    // Asynchronously load the object info over several frames to avoid lag spikes.
    private IEnumerator DisplayObjectInfoCoroutine(GameObject target)
    {
        #if UNITY_EDITOR
        prefabBrowserPathText.text = GetProjectLocation(target);
        #endif
        prefabHierarchyPathText.text = GetHierarchyPath(target);
        if(prefabHierarchyPathText.text != "" || prefabHierarchyPathText.text != "") pathPanel.SetActive(true);
        
        // Clear previous UI elements
        foreach (Transform child in scrollAreaContent.transform)
        {
            Destroy(child.gameObject);
        }
        // Yield a frame after clearing UI.
        yield return null;

        Component[] newComponents = target.GetComponents<Component>();
        
        foreach (Component component in newComponents)
        {
            if (excludedComponents.Contains(component.GetType().Name))
                continue;

            // Instantiate a new collapsible UI element (or fetch one from a pool)
            GameObject collapsible = Instantiate(collapsiblePrefab, scrollAreaContent.transform, false);
            var existingComponent = components.FirstOrDefault(c => c.Key.GetType().Name == component.GetType().Name);
            if (components.ContainsKey(component) || existingComponent.Key != null)
            {
                Destroy(existingComponent.Value);
                components.Remove(existingComponent.Key);
            }

            components.Add(component, collapsible);
            
            var headerTextTransform = collapsible.transform.Find("HeaderButton/HeaderText");
            if (headerTextTransform != null)
            {
                TMP_Text headerTMP = headerTextTransform.GetComponent<TMP_Text>();
                if (headerTMP != null)
                    headerTMP.text = component.GetType().Name;
                else
                    Debug.LogError("TMP_Text component not found on HeaderText.");
            }
            else
            {
                Debug.LogError("HeaderText not found. Check the hierarchy path.");
            }

            // Yield after processing each component to spread the workload.
            yield return null;
        }
    }
    
    private void AddComponentUI()
    {
        foreach (KeyValuePair<Component, GameObject> component in components)
        {
            componentInspector.collapsible = component.Value;
            componentInspector.AddComponentUI(component.Key);
        }
    }

    private string GetHierarchyPath(GameObject obj)
    {
        StringBuilder path = new StringBuilder(obj.name);
        Transform current = obj.transform.parent;
        while (current != null)
        {
            path.Insert(0, current.name + "/");
            current = current.parent;
        }
        return path.ToString();
    }

    private string GetProjectLocation(GameObject target)
    {
        string scenePath = GetHierarchyPath(target);
        string searchName = ExtractSearchName(scenePath);
        return FindPrefabInAssets(searchName);
    }

    private string ExtractSearchName(string scenePath)
    {
        string[] parts = scenePath.Split('/');
        return parts.Length > 1 && parts[^1] == "default" ? parts[^2] : parts[^1];
    }

    private string FindPrefabInAssets(string searchName)
    {
#if UNITY_EDITOR
        string[] allPrefabGUIDs = AssetDatabase.FindAssets("t:Prefab");
        foreach (string guid in allPrefabGUIDs)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab != null && prefab.name == searchName)
            {
                return assetPath;
            }
        }
#endif
        return "Prefab not found.";
    }

    private void ClearDisplay()
    {
        prefabBrowserPathText.text = "";
        pathPanel.SetActive(false);
        foreach (Transform child in scrollAreaContent.transform)
        {
            Destroy(child.gameObject);
        }
    }

    private void CopyToClipboard(string text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            GUIUtility.systemCopyBuffer = text;
            Debug.Log($"Copied to clipboard: {text}");
        }
    }
}
